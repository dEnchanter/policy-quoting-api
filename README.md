# PolicyQuoting.Api

A learning-oriented **insurtech** backend built with **ASP.NET Core (.NET 10)** — an
auto-insurance platform covering quoting, policy issuance, claims processing, real-time
notifications, and machine-learned fraud scoring.

The project was built module by module as a way to learn both .NET and insurtech
domain modelling from scratch. Each module has a design spec in
[`docs/specs/`](docs/specs) and was committed as a self-contained slice.

## What it does

| Domain | Capability |
|---|---|
| **Quoting** | Submit customer + vehicle details, get a premium calculated from driver age, vehicle value, and vehicle age |
| **Policies** | Accept a quote to issue a policy; view policies (scoped to the owner) |
| **Claims** | File a claim against an active policy and move it through a state machine (`Submitted → UnderReview → Approved/Rejected`) with enforced transitions |
| **Auth** | Register / login with JWTs; role-based authorization (Policyholder vs Reviewer) and per-user data scoping |
| **Real-time** | Live claim-status updates over SignalR — policyholders see their own claims, reviewers get a dashboard feed |
| **Fraud scoring** | An ML.NET classifier scores each claim for fraud risk at file-time; visible to reviewers only |

## Tech stack

- **ASP.NET Core Web API** (.NET 10, controller-based)
- **Entity Framework Core** + **SQLite** (code-first migrations)
- **JWT bearer authentication** (`Microsoft.AspNetCore.Authentication.JwtBearer`), PBKDF2 password hashing
- **SignalR** for real-time push
- **ML.NET** (`Microsoft.ML`) for fraud classification
- **Swagger / OpenAPI** for interactive API docs
- **xUnit** test suite (33 tests)

## Architecture

A single, layered Web API project organised by responsibility:

```
PolicyQuoting.Api/
  Controllers/   HTTP endpoints (thin — parse, call a service, map a response)
  Services/      Business logic behind interfaces (quoting, policies, claims, auth, tokens)
  Data/          EF Core DbContext
  Models/        Domain entities (Customer, Vehicle, Quote, Policy, Claim, User)
  Dtos/          Request/response shapes (never expose entities directly)
  Fraud/         ML.NET pipeline (features, trainer, scorer)
  Realtime/      SignalR hub + claim notifier
  Exceptions/    Domain exceptions mapped to HTTP status codes by middleware
  Middleware/    Global exception handling
  Migrations/    EF Core schema history
  wwwroot/       Static SignalR test page
PolicyQuoting.Api.Tests/   xUnit tests (unit + in-memory-SQLite integration)
docs/                      Learning guides + per-module design specs
```

Cross-cutting decisions: dependency injection everywhere, DTOs decoupled from entities,
a single global exception-handling middleware mapping domain exceptions to status codes,
and ownership/authorization derived through the `Quote.UserId` "ownership root".

## Getting started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- The EF Core CLI tool: `dotnet tool install --global dotnet-ef`

### Setup

```bash
# 1. Restore & build
dotnet build

# 2. Set the JWT signing key (stored in user-secrets, never committed)
cd PolicyQuoting.Api
dotnet user-secrets set "Jwt:Key" "<a long random secret, at least 32 bytes>"

# 3. Create the SQLite database
dotnet ef database update

# 4. Run (trains the fraud model on first start, then listens on http://localhost:5263)
dotnet run
```

Open **http://localhost:5263/swagger** for the interactive API, or
**http://localhost:5263/index.html** for the live SignalR claim feed.

### Running the tests

```bash
dotnet test
```

## Typical flow

1. `POST /api/auth/register` then `POST /api/auth/login` → receive a JWT.
2. `POST /api/quotes` (as a policyholder) → get a premium quote.
3. `POST /api/quotes/{id}/accept` → issue a policy.
4. `POST /api/claims` → file a claim (scored for fraud at file-time).
5. As a **Reviewer**: `POST /api/claims/{id}/start-review`, then `approve` / `reject`.
6. Watch status changes arrive live on the SignalR test page.

## Learning docs

Written alongside the build, in [`docs/`](docs):
- [C# from A to Z](docs/csharp-a-to-z.md) — language essentials in depth
- [ASP.NET Core from A to Z](docs/aspnet-a-to-z.md) — the framework, plus real-time & AI/ML
- [.NET setup guide](docs/dotnet-setup-guide.md) — reusable project-setup checklist
- [Design specs](docs/specs) — one per module (claims, auth, SignalR, fraud scoring)

## Notes & scope

This is a learning project. Deliberate simplifications include: SQLite instead of a
production database, a synthetic-data-trained fraud model (mechanics over accuracy),
single-server SignalR (no Redis backplane), and no token refresh/revocation. Each
module's design spec calls out what was deferred and why.
