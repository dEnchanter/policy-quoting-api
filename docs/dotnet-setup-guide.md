# Setting up a .NET Web API project from scratch

A reusable checklist for spinning up a new ASP.NET Core Web API + EF Core project.
Written from the steps used to build `PolicyQuoting.Api` in this repo — reuse it for
the next service (e.g. claims processing) or any new .NET API project.

## 1. Prerequisites

Check the SDK is installed and see which version you're targeting:

```bash
dotnet --version
```

.NET ships a new major version every November; even-numbered versions (8, 10, 12...)
are LTS (Long Term Support, ~3 years of support) — prefer those for anything beyond a
throwaway experiment.

## 2. Create the solution and Web API project

A **solution** (`.sln`/`.slnx`) is a container that groups related projects (API,
tests, etc.) so tools can treat them as one workspace.

```bash
dotnet new sln -n <ProjectName>
dotnet new webapi -n <ProjectName>.Api --use-controllers -f net10.0 -o <ProjectName>.Api
dotnet sln add <ProjectName>.Api/<ProjectName>.Api.csproj
```

`--use-controllers` gets you the classic Controllers → Services → Data pattern
instead of the newer Minimal API style (`app.MapGet(...)` in `Program.cs`).
Controllers are the more common/transferable pattern to learn first.

## 3. Restore and build — watch for these two failure modes

```bash
dotnet restore
dotnet build
```

**No NuGet sources configured.** If restore fails with `NU1100: Unable to resolve...`,
check whether any package sources are registered at all:

```bash
dotnet nuget list source
```

If it says "No sources found," the machine's NuGet config (`%APPDATA%\NuGet\NuGet.Config`)
has an empty `<packageSources>` list. Fix by re-adding the public feed:

```bash
dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org
```

**Known-vulnerable transitive packages.** `dotnet restore`/`build` will emit an
`NU1903` warning if a package you depend on (even indirectly) has a known CVE. Don't
ignore these:

```bash
dotnet list package --vulnerable --include-transitive
```

For each one, check the vulnerable version range and available versions, then pin a
patched version directly in the `.csproj` (this overrides the transitive version
NuGet would otherwise pick):

```bash
curl -s "https://api.nuget.org/v3-flatcontainer/<package-name-lowercase>/index.json"
```

Add a direct `<PackageReference Include="<Package>" Version="<patched-version>" />`
for the flagged package. Watch for major-version jumps breaking compatibility with
whatever pulled the package in — rebuild after pinning to confirm.

## 4. Add EF Core + a database provider

SQLite is a good default for learning: file-based, zero setup, real SQL (unlike the
`InMemory` provider, which lies about some behaviors like transactions/constraints).

```bash
cd <ProjectName>.Api
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
dotnet add package Microsoft.EntityFrameworkCore.Design
```

Re-run the vulnerability check after adding packages — EF Core's SQLite provider
has historically pulled in a vulnerable version of `SQLitePCLRaw.lib.e_sqlite3`.

## 5. Add Swagger UI (if targeting .NET 9+)

Since .NET 9, the `webapi` template only wires up OpenAPI *JSON* generation
(`AddOpenApi()` / `MapOpenApi()`), not a browsable UI. Add Swashbuckle for an
interactive UI you can test from a browser:

```bash
dotnet add package Swashbuckle.AspNetCore
```

In `Program.cs`:

```csharp
builder.Services.AddSwaggerGen();
// ...
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}
```

Browse to `/swagger` once running.

## 6. Define entities and DbContext

Entities are plain C# classes; EF Core treats a property named `Id` (or
`<ClassName>Id`) as the primary key by convention — no attribute needed for the
simple cases.

```csharp
public class Widget
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
```

The `DbContext` exposes each entity type as a `DbSet<T>` and tracks changes so
`SaveChanges()` can generate the right SQL:

```csharp
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Widget> Widgets => Set<Widget>();
}
```

Register it and point it at a connection string (in `appsettings.json`, under
`ConnectionStrings:Default`):

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
```

## 7. Create and apply the first migration

Install the EF Core CLI tool once per machine if it's missing:

```bash
dotnet ef --version || dotnet tool install --global dotnet-ef
```

Then, from the API project directory:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

`migrations add` diffs your `DbContext`/entities against the last known snapshot and
generates a C# migration file describing the schema change. `database update` runs
it against the actual database, creating tables/columns/foreign keys.

## 8. Project structure (Controllers pattern)

```
<ProjectName>.Api/
  Controllers/   — thin HTTP layer: parse request, call a service, map to a response DTO
  Services/      — business logic, interfaces (IFooService) + implementations
  Data/          — DbContext
  Models/        — EF entities (mapped to tables)
  Dtos/          — request/response shapes exposed over HTTP (never expose entities directly —
                   avoids circular-reference serialization issues and decouples the API
                   contract from the DB schema)
  Exceptions/    — custom exceptions the service layer throws (NotFoundException, etc.)
  Middleware/    — cross-cutting concerns, e.g. a global exception handler
```

Register services for dependency injection in `Program.cs`, matching lifetimes to
what they depend on. `AddDbContext` registers `Scoped` (one instance per HTTP
request) by default — anything that depends on the `DbContext` should also be
`Scoped`, or you risk a "captive dependency" bug.

```csharp
builder.Services.AddScoped<IFooService, FooService>();
```

`[ApiController]` on a controller enables automatic model validation: any
`[Required]`/`[Range]`/etc. attributes on your DTOs are checked before the action
runs, returning a 400 with field-level errors automatically — no manual
`ModelState.IsValid` checks needed.

## 9. Global exception handling

Custom exceptions (e.g. `NotFoundException`, `ConflictException`) let the service
layer signal outcomes without knowing about HTTP. A middleware maps them to status
codes in one place:

```csharp
app.UseMiddleware<ExceptionHandlingMiddleware>();
```

## 10. Add a test project

```bash
dotnet new xunit -n <ProjectName>.Api.Tests -f net10.0
dotnet sln add <ProjectName>.Api.Tests/<ProjectName>.Api.Tests.csproj
dotnet add <ProjectName>.Api.Tests reference <ProjectName>.Api
dotnet test
```

Use `[Fact]` for a single test, `[Theory]` + `[InlineData(...)]` when the same test
body should run against multiple input/expected-output pairs.

## 11. Run it

```bash
dotnet run --project <ProjectName>.Api
```

Check `Properties/launchSettings.json` for the port/profile. Browse to
`http://localhost:<port>/swagger` to exercise endpoints interactively.

## Quick troubleshooting reference

| Symptom | Likely cause | Fix |
|---|---|---|
| `NU1100: Unable to resolve...` | No NuGet sources configured | `dotnet nuget add source https://api.nuget.org/v3/index.json -n nuget.org` |
| `NU1903` warning on restore/build | Known-vulnerable transitive package | Pin a patched version directly in the `.csproj` |
| `dotnet ef` command not found | EF Core CLI tool not installed | `dotnet tool install --global dotnet-ef` |
| Build breaks after pinning a package version | Jumped to a major version with breaking API changes | Pin the *latest patched version within the same major line* instead |
