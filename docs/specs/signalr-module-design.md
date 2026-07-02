# SignalR real-time module — design spec

Date: 2026-07-02
Status: Approved, ready to implement

The fourth slice. Adds server-push real-time notifications so clients see claim status
changes the instant they happen, instead of polling. Teaches SignalR hubs, groups,
role/user-scoped targeting, and authenticating a WebSocket with a JWT.

## The hub

`ClaimsHub` at route `/hubs/claims`, marked `[Authorize]` (only authenticated users can
connect). Clients only receive messages — no invokable server methods.

On `OnConnectedAsync`, read the caller's JWT claims and assign groups:
- every connection joins `user-{userId}` — the owner's private channel
- reviewers additionally join `reviewers` — the dashboard firehose

Groups are how SignalR targets a subset of connections. A user with two browser tabs
has two connections in the same `user-{id}` group; both get the message.

## Pushing events

Inject `IHubContext<ClaimsHub>` into `ClaimService`. After a claim is filed or
transitions (and after `SaveChangesAsync`), push a `ReceiveClaimUpdate` message with a
`ClaimNotification` payload:

```
ClaimNotification { string Action, int ClaimId, int PolicyId, string Status, DateTime At }
```

| Trigger | Action | Sent to |
|---|---|---|
| FileClaim | "Filed" | owner group + reviewers |
| StartReview / Approve / Reject | "StatusChanged" | owner group + reviewers |

Owner id is `claim.Policy.Quote.UserId`, already loaded by the service.

## Authenticating the WebSocket

Browsers can't set an `Authorization` header on the WebSocket handshake, so the JS
client sends the token as `?access_token=...`. Configure the existing JwtBearer setup's
`OnMessageReceived` event to copy that query value into the token **only for `/hubs/*`
paths** (so normal API calls still use the header). This is the standard SignalR + JWT
pattern.

## Test page

A static `wwwroot/index.html` + JS (using `@microsoft/signalr` from a CDN):
- log in via `/api/auth/login` to obtain a token
- connect to `/hubs/claims?access_token=<token>`
- render a live log of incoming `ReceiveClaimUpdate` payloads

Served via `UseStaticFiles`. Same-origin as the API, so no CORS needed. Open it as a
policyholder in one window and a reviewer in another to watch scoped updates arrive.

## Wiring (Program.cs)

- `builder.Services.AddSignalR();`
- `app.UseStaticFiles();`
- `app.MapHub<ClaimsHub>("/hubs/claims");`
- JwtBearer `OnMessageReceived` query-string token for hub paths.

No new NuGet package — SignalR server ships in the ASP.NET Core shared framework; the
client is the CDN script.

## Verification

- Reviewer window sees all claim activity; policyholder window sees only their own
  claim's updates.
- Filing and each transition produce a live message in the right windows.
- Unauthenticated connect is rejected.

## Out of scope (deliberately deferred)

- **Scale-out backplane** (Redis / Azure SignalR Service) — single-server only for now;
  code will note where a backplane plugs in.
- **Delivery guarantees** — push is in-process after SaveChanges; no outbox/retry. A
  failed push does not roll back the committed DB change.
- Presence, typing indicators, client→server messaging, reconnection-state replay.
