# Auth module — design spec

Date: 2026-07-02
Status: Approved, ready to implement

The third slice. Adds authentication (who you are) and authorization (what you may do)
to a currently wide-open API. Teaches password hashing, JWT issuance/validation,
`[Authorize]`, role-based authorization, and per-user data scoping.

## Domain additions

- `User` — Id, Email (unique), PasswordHash, Role (`UserRole`), CreatedAt.
- `UserRole` enum — `Policyholder`, `Reviewer`.
- `Quote.UserId` — nullable FK → User. The **ownership root**: Policy derives from
  Quote, Claim is against a Policy, so ownership of all three is found by walking back
  to `Quote.UserId`. Nullable because pre-auth quotes have no owner; new quotes always
  set it.

## Password storage

Use the framework's `PasswordHasher<User>` (PBKDF2, per-password salt, many
iterations). Never store the raw password. Login hashes the supplied password and
compares via the hasher's verify (constant-time, handles the salt).

## JWT

On login, issue a signed JWT with claims: user id (`sub` / NameIdentifier), email,
and role (`ClaimTypes.Role`, so `[Authorize(Roles = ...)]` works). Symmetric key,
HMAC-SHA256. Client sends `Authorization: Bearer <token>`; JwtBearer middleware
validates signature + expiry and populates `HttpContext.User`.

**Signing key** comes from configuration key `Jwt:Key`, stored in **user-secrets**
(not committed). App **fails fast** at startup with a clear message if it's missing or
too short. Also configured: `Jwt:Issuer`, `Jwt:Audience`, token lifetime.

## Endpoints (AuthController, route `api/auth`)

| Method + path | Purpose | Body | Returns |
|---|---|---|---|
| POST /api/auth/register | create account | email, password, (optional role) | 201 + user id/email/role |
| POST /api/auth/login | authenticate | email, password | 200 + token + expiresAt |

Register defaults to `Policyholder`. It accepts an optional role for demo convenience,
with a code comment that production would restrict Reviewer creation to admins.

## Authorization rules on existing endpoints

| Endpoint | Rule |
|---|---|
| POST /api/quotes | Authenticated; stamps `Quote.UserId` = caller |
| GET /api/quotes/{id}, POST /accept | Owner or Reviewer |
| GET /api/policies/{id} | Owner or Reviewer |
| GET /api/policies | Policyholder → own; Reviewer → all |
| POST /api/claims (file) | Authenticated; referenced policy must be owned by caller (or caller is Reviewer) |
| GET /api/claims/{id} | Owner or Reviewer |
| GET /api/claims (list) | Policyholder → own; Reviewer → all |
| POST /api/claims/{id}/start-review, /approve, /reject | Reviewer only |

## Surfacing the caller to services

`ICurrentUser` (scoped, wraps `IHttpContextAccessor`) exposes `UserId` and `Role`.
Services use it to filter queries and enforce ownership. Ownership failures throw a new
`ForbiddenException` → **403**, mapped in the existing exception middleware. `[Authorize]`
handles the 401 (no/invalid token) case automatically.

Ownership is derived through navigation:
- Quote: `quote.UserId == currentUserId`
- Policy: `policy.Quote.UserId == currentUserId`
- Claim: `claim.Policy.Quote.UserId == currentUserId`

Reviewers bypass ownership checks.

## Packages

- `Microsoft.AspNetCore.Authentication.JwtBearer`
- `Microsoft.Extensions.Identity.Core` (for `PasswordHasher<T>`)

Vulnerability-checked on add, like all prior packages.

## Swagger

Add a Bearer security definition so Swagger UI shows an "Authorize" button and sends
the `Authorization` header on try-it-out calls.

## Testing

- Unit: token generation produces the expected claims; authorization/ownership logic
  (policyholder can't see/act on another's data; reviewer can).
- Manual E2E: register two policyholders + rely on a reviewer account; show a
  policyholder blocked (403) from another's claim and from approving; reviewer
  succeeds.

## Out of scope (deliberately deferred)

- Token refresh / logout / revocation (tokens simply expire).
- Tying `Customer` to `User` as a profile (Customer stays per-quote data for now).
- Email verification, password reset, account lockout, admin role.
