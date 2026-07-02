# ASP.NET Core from A to Z — the essentials, in depth

A learning guide to ASP.NET Core, the framework behind `PolicyQuoting.Api`. It goes
deep on how a request flows through the system, the building blocks you'll use every
day, and then extends into **real-time apps (SignalR)** and **AI/ML integration**.

Read the C# guide (`csharp-a-to-z.md`) first — this assumes you know classes,
interfaces, async/await, and generics.

---

## 1. What ASP.NET Core is

ASP.NET Core is a cross-platform framework for building web apps and APIs on .NET.
"Core" distinguishes it from the old Windows-only .NET Framework ASP.NET. It's:

- **Cross-platform** — runs on Windows, Linux, macOS, containers.
- **Fast** — one of the fastest mainstream web frameworks (built on the Kestrel web
  server).
- **Modular** — you compose the features you need via middleware and services.
- **Unified** — Web APIs, server-rendered pages (Razor/Blazor), real-time (SignalR),
  and gRPC all share one host and DI system.

Our project is a **Web API**: it speaks HTTP + JSON, no HTML UI. That's the most
common starting point and what most backend/insurtech/fintech work looks like.

---

## 2. The host and `Program.cs` — how an app boots

Everything starts in `Program.cs`. Modern ASP.NET Core uses the **minimal hosting
model**: a builder configures services, then an app configures the request pipeline.

```csharp
var builder = WebApplication.CreateBuilder(args);

// --- 1. SERVICE REGISTRATION (the DI container) ---
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cs));
builder.Services.AddScoped<IQuoteService, QuoteService>();

var app = builder.Build();

// --- 2. MIDDLEWARE PIPELINE (how each request is processed) ---
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();   // start listening
```

Two distinct phases live here, and mixing them up is a common beginner error:
1. **Before `Build()`** — you register *services* (things that can be created and
   injected). This is configuration of *what exists*.
2. **After `Build()`** — you assemble the *middleware pipeline*. This is *what happens*
   to each request.

---

## 3. Dependency Injection (DI) — the heart of ASP.NET Core

DI is built into the framework; you don't add a library. The idea: a class declares
what it *needs* via constructor parameters, and the framework *provides* those
dependencies. You never `new` up your services by hand.

```csharp
public class QuotesController : ControllerBase
{
    private readonly IQuoteService _quoteService;

    // The framework sees this constructor and supplies an IQuoteService.
    public QuotesController(IQuoteService quoteService) => _quoteService = quoteService;
}
```

For that to work, you register the mapping from interface → implementation:

```csharp
builder.Services.AddScoped<IQuoteService, QuoteService>();
```

**Why this matters:** loose coupling and testability. The controller doesn't know or
care which `IQuoteService` it gets — in production it's `QuoteService`, in a unit test
it's a fake. Change an implementation in one place; nothing else breaks.

### Service lifetimes (get this right)

| Lifetime | Created | Use for |
|---|---|---|
| **Transient** | Every time it's requested | Lightweight, stateless services |
| **Scoped** | Once per HTTP request | Anything using `DbContext`; most business services |
| **Singleton** | Once for the app's lifetime | Caches, config, thread-safe stateless helpers |

The classic bug is a **captive dependency**: a singleton that depends on a scoped
`DbContext` accidentally keeps that DbContext alive forever, across requests. Rule:
a service may only depend on things with an *equal or longer* lifetime. `DbContext` is
scoped, so our `QuoteService`/`PolicyService` are scoped too.

---

## 4. The middleware pipeline

A request passes through an ordered chain of **middleware** components. Each can
inspect/modify the request, short-circuit it, or pass it to the next one — then do
something on the way back out. It's like an onion; the request goes in through each
layer and the response comes back out through them in reverse.

```
Request → [Exception handler] → [HTTPS redirect] → [Auth] → [Routing → Controller] → Response
                    ↑___________________ response flows back out ___________________|
```

**Order matters.** We register `ExceptionHandlingMiddleware` first so it wraps
everything after it and can catch exceptions thrown deeper in the pipeline. Our
custom middleware:

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try { await _next(context); }             // call the rest of the pipeline
    catch (NotFoundException ex) { /* write 404 */ }
    catch (ConflictException ex) { /* write 409 */ }
    catch (Exception ex)         { /* log + write 500 */ }
}
```

Common built-in middleware: `UseRouting`, `UseAuthentication`, `UseAuthorization`,
`UseCors`, `UseStaticFiles`, `UseHttpsRedirection`. You can write your own for
cross-cutting concerns (logging, timing, tenant resolution).

---

## 5. Controllers, routing, and model binding

A **controller** groups related endpoints (actions). `[ApiController]` opts into Web
API conventions; attribute routing maps URLs to methods.

```csharp
[ApiController]
[Route("api/quotes")]                       // base path for this controller
public class QuotesController : ControllerBase
{
    [HttpPost]                              // POST /api/quotes
    public async Task<ActionResult<QuoteResponse>> CreateQuote(CreateQuoteRequest request)
    { ... }

    [HttpGet("{id:int}")]                   // GET /api/quotes/42  (":int" is a route constraint)
    public async Task<ActionResult<QuoteResponse>> GetQuote(int id) { ... }

    [HttpPost("{id:int}/accept")]           // POST /api/quotes/42/accept
    public async Task<ActionResult<PolicyResponse>> AcceptQuote(int id) { ... }
}
```

**Model binding** automatically maps incoming data to your parameters:
- Route values (`{id}`) → matching parameter names
- JSON request body → complex-type parameters (`CreateQuoteRequest request`)
- Query string (`?page=2`) → simple parameters
- You can be explicit: `[FromBody]`, `[FromRoute]`, `[FromQuery]`, `[FromHeader]`.

**Model validation** is automatic with `[ApiController]`: the data annotations on your
DTO (`[Required]`, `[Range]`, `[MaxLength]`) are checked before your action runs. If
invalid, the framework returns a `400` with a structured error body — you write zero
validation code. (We verified this: posting `year: 1900` returned field-level errors.)

**Action results** describe the HTTP response:
```csharp
return Ok(dto);                                    // 200 + body
return CreatedAtAction(nameof(GetQuote), new { id }, dto);  // 201 + Location header
return NotFound();                                 // 404
return BadRequest(errors);                         // 400
return NoContent();                                // 204
```
`ActionResult<T>` lets you return either a typed body or a status result from the same
method.

---

## 6. Configuration & options

Configuration comes from layered sources (later overrides earlier): `appsettings.json`
→ `appsettings.{Environment}.json` → environment variables → command-line args →
**user secrets** (dev-only secret store) → a cloud key vault in production.

```csharp
var cs = builder.Configuration.GetConnectionString("Default");   // from appsettings.json
var val = builder.Configuration["SomeSection:Key"];
```

The **environment** (`Development`, `Staging`, `Production`) is read from
`ASPNETCORE_ENVIRONMENT`. We gate Swagger behind `if (app.Environment.IsDevelopment())`
so it's not exposed in production. **Never** commit real secrets to `appsettings.json`;
use user secrets locally (`dotnet user-secrets`) and a vault/env vars in production.

The **Options pattern** binds a config section to a strongly-typed class you can inject:
```csharp
builder.Services.Configure<QuotingOptions>(builder.Configuration.GetSection("Quoting"));
// then inject IOptions<QuotingOptions>
```

---

## 7. Data access with EF Core (the persistence layer)

EF Core is the ORM that maps C# objects to database tables. The `DbContext` is your
unit of work and query gateway; `DbSet<T>` is a table.

```csharp
// Query — LINQ is translated to SQL and executed in the database:
var quote = await _db.Quotes
    .Include(q => q.Customer)      // JOIN in related data (eager loading)
    .Include(q => q.Vehicle)
    .FirstOrDefaultAsync(q => q.Id == id);

// Write — change tracking + SaveChanges generates INSERT/UPDATE/DELETE:
_db.Quotes.Add(quote);             // EF also inserts the new Customer/Vehicle it references
await _db.SaveChangesAsync();
```

Key ideas:
- **Change tracking:** EF watches loaded entities; `SaveChangesAsync()` writes only
  what changed, in a transaction.
- **Migrations:** schema changes are code. `dotnet ef migrations add X` generates a
  migration; `dotnet ef database update` applies it. Your DB schema evolves with your
  model, versioned in source control.
- **Async all the way:** use `ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`
  in web apps so DB waits don't block threads.
- **Watch for N+1 queries:** looping and lazy-loading a related entity per iteration
  fires one query per row. Use `.Include()` or projection to fetch in one round trip.
- **Project to DTOs** to avoid over-fetching and serialization cycles (we map entities
  → response DTOs before returning).

---

## 8. Cross-cutting essentials

- **Logging:** `ILogger<T>` is injectable everywhere. Structured logging:
  `_logger.LogInformation("Issued policy {PolicyNumber}", number);`. Providers ship
  logs to console, files, or platforms like Seq/Application Insights.
- **Authentication & Authorization:** *authn* = who you are, *authz* = what you're
  allowed to do. JWT bearer tokens are the standard for APIs
  (`AddAuthentication().AddJwtBearer(...)`); protect endpoints with `[Authorize]`,
  open them with `[AllowAnonymous]`, and use roles/policies for finer control.
- **CORS:** browsers block cross-origin calls by default; `AddCors` + `UseCors` lets
  a front-end on another domain call your API.
- **API documentation:** OpenAPI/Swagger describes your endpoints; Swagger UI gives an
  interactive test page (we added Swashbuckle for this).
- **Versioning, rate limiting, health checks, output caching** are all first-class
  add-ons you'll grow into.
- **Testing:** unit-test services in isolation (like our `PremiumCalculatorTests`);
  integration-test the whole pipeline with `WebApplicationFactory<T>`, which spins up
  the app in-memory and lets you send real HTTP requests.

---

## 9. Request lifecycle — putting it together

A `POST /api/quotes` in our app:

1. **Kestrel** receives the HTTP request.
2. **Middleware pipeline** runs: exception handler wraps everything, HTTPS redirect,
   auth (none here), then routing.
3. **Routing** matches the URL+verb to `QuotesController.CreateQuote`.
4. **DI** constructs the controller, injecting a scoped `QuoteService` (which gets a
   scoped `AppDbContext` and an `IPremiumCalculator`).
5. **Model binding** deserializes the JSON body into `CreateQuoteRequest`;
   **validation** checks the data annotations (400 if bad).
6. The action calls `_quoteService.CreateQuoteAsync(...)` → premium calculated → EF
   inserts Customer + Vehicle + Quote in a transaction.
7. The action maps the entity to `QuoteResponse` and returns `201 Created`.
8. The response flows back out through the middleware and to the client.
9. The DI **scope ends**; the `DbContext` is disposed.

---

## 10. Real-time applications with SignalR

Plain HTTP is request/response: the client asks, the server answers, done. Real-time
apps need the **server to push** to clients (live dashboards, chat, notifications,
price tickers, claim-status updates). **SignalR** is ASP.NET Core's real-time library.
It uses **WebSockets** when available (a persistent two-way connection) and
automatically falls back to other transports when not.

Core concept: a **Hub** is a server class that clients connect to and call methods on,
and which can call methods back on connected clients.

```csharp
// Server: a hub
public class NotificationsHub : Hub
{
    // Clients can invoke this; it broadcasts to everyone.
    public async Task Broadcast(string message) =>
        await Clients.All.SendAsync("ReceiveNotification", message);
}

// Program.cs
builder.Services.AddSignalR();
app.MapHub<NotificationsHub>("/hubs/notifications");
```

From anywhere in your app (e.g. after issuing a policy), push to clients by injecting
`IHubContext<NotificationsHub>`:

```csharp
public class PolicyService
{
    private readonly IHubContext<NotificationsHub> _hub;
    public PolicyService(IHubContext<NotificationsHub> hub) => _hub = hub;

    public async Task<Policy> AcceptQuoteAsync(int id)
    {
        // ... issue policy ...
        await _hub.Clients.All.SendAsync("ReceiveNotification",
            $"Policy {policy.PolicyNumber} issued");
        return policy;
    }
}
```

A browser client (JavaScript) connects and listens:

```javascript
const conn = new signalR.HubConnectionBuilder().withUrl("/hubs/notifications").build();
conn.on("ReceiveNotification", msg => console.log("Live:", msg));
await conn.start();
```

Key features you'll use:
- **Groups:** `Clients.Group("policy-42")` to target subsets (e.g. only users watching
  one claim). Add/remove connections with `Groups.AddToGroupAsync`.
- **Targeting:** `Clients.All`, `Clients.Caller`, `Clients.Others`, `Clients.User(id)`.
- **Scale-out:** across multiple servers, a **backplane** (Redis, or Azure SignalR
  Service) keeps all instances in sync so a message from one server reaches clients
  connected to another.
- **Strongly-typed hubs:** `Hub<IClient>` gives compile-time-checked client method
  calls instead of magic strings.

**Insurtech fit:** live claim-status timelines, agent dashboards that update as quotes
come in, real-time fraud/risk alerts, collaborative underwriting. It would slot
naturally into the claims module as the next thing we build.

---

## 11. AI and Machine Learning with .NET

.NET is a strong platform for *integrating* and *serving* AI/ML, and increasingly for
building it. Three tiers, from most to least common in practice:

### Tier 1 — Call hosted AI models (LLMs) via an SDK

The most common modern pattern: your API calls a large language model for
summarization, classification, extraction, or chat. **Microsoft.Extensions.AI**
provides a unified `IChatClient` abstraction so you can swap providers without
rewriting call sites; **Semantic Kernel** is the fuller orchestration framework
(prompts, planning, tools, memory, RAG).

```csharp
// Conceptual: register a chat client, then inject and use it.
builder.Services.AddChatClient(/* provider config */);

public class ClaimTriageService
{
    private readonly IChatClient _chat;
    public ClaimTriageService(IChatClient chat) => _chat = chat;

    public async Task<string> SummariseClaimAsync(string claimNarrative)
    {
        var response = await _chat.GetResponseAsync(
            $"Summarise this insurance claim in two sentences:\n{claimNarrative}");
        return response.Text;
    }
}
```

Patterns to know:
- **RAG (Retrieval-Augmented Generation):** embed your documents into a **vector
  database** (Azure AI Search, Qdrant, Postgres+pgvector), retrieve the most relevant
  chunks for a query, and feed them to the LLM so it answers from *your* data (policy
  wordings, underwriting guidelines).
- **Tool/function calling:** let the model call your C# methods (e.g. "look up this
  policy") as part of answering.
- **Structured output:** have the model return JSON you deserialize into a DTO — great
  for extracting fields from unstructured claim text.
- Treat the model as an unreliable external dependency: validate outputs, handle
  timeouts/retries, never trust it with authority it shouldn't have, and watch cost.

### Tier 2 — Classical ML in .NET with ML.NET

**ML.NET** is Microsoft's open-source ML framework for training and running classical
models *entirely in C#* — no Python required. It fits tabular, business-data problems
that are the bread and butter of insurtech:

- **Regression** — predict a premium or expected claim cost from features.
- **Binary/multiclass classification** — fraud/not-fraud, risk tier, claim approve/deny.
- **Anomaly detection** — flag unusual claims.
- **Recommendation, forecasting** — cross-sell, reserving.

```csharp
var ml = new MLContext();
IDataView data = ml.Data.LoadFromTextFile<PolicyRecord>("history.csv", hasHeader: true);

var pipeline = ml.Transforms.Concatenate("Features", "DriverAge", "VehicleValue", "VehicleAge")
    .Append(ml.Regression.Trainers.Sdca(labelColumnName: "Premium"));

var model = pipeline.Fit(data);                 // train
ml.Model.Save(model, data.Schema, "model.zip"); // persist

// Later, in the API — load once, predict per request:
var engine = ml.Model.CreatePredictionEngine<PolicyRecord, PremiumPrediction>(model);
var predicted = engine.Predict(newRecord).Premium;
```

You could evolve our rule-based `PremiumCalculator` into an ML.NET model trained on
historical policies — same interface (`IPremiumCalculator`), swapped implementation.
That's exactly the payoff of coding against interfaces.

### Tier 3 — Run deep-learning models (ONNX / TorchSharp)

For neural networks (image, NLP, custom deep models): train anywhere (often Python),
export to the open **ONNX** format, and run it in .NET with **ONNX Runtime** for fast,
cross-platform inference inside your API. `TorchSharp` gives near-native PyTorch in C#
if you want to train in .NET too. Use these for document OCR/classification (claim
photos, forms), computer-vision damage assessment, etc.

### Serving any of these

Whichever tier, the .NET web patterns are the same: wrap the model behind a service
interface, register it (usually **singleton** — load the model once, it's expensive
and thread-safe for inference), inject it into a controller, and expose a prediction
endpoint. Combine with **SignalR** to stream results (e.g. token-by-token LLM output,
or live fraud scores).

---

## 12. Where to go next

- Official docs: <https://learn.microsoft.com/aspnet/core/> (versioned, high quality).
- Build the **claims module** in this repo — it'll exercise more of the framework:
  a state machine/workflow, relationships to existing policies, and a natural home for
  SignalR (live status) and ML.NET (fraud scoring).
- Grow the cross-cutting skills in order of real-world need: **auth (JWT)** →
  **integration testing** → **structured logging + config for environments** →
  **background jobs** (`IHostedService`) → **containerization** (Docker) → deployment.

The essentials to internalize: **DI + service lifetimes, the middleware pipeline,
controllers + model binding/validation, EF Core querying/migrations, and
configuration per environment.** Everything else — SignalR, AI/ML, auth — plugs into
those same foundations.
