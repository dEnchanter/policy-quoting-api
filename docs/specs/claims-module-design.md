# Claims module — design spec

Date: 2026-07-02
Status: Approved, ready to implement

The second slice of the insurtech project. Where the quoting module taught CRUD +
business rules, the claims module teaches a **state machine**: an entity that moves
through a defined set of statuses, with only certain transitions allowed.

## Goal

Let a policyholder file a claim against an active policy and let a reviewer move it
through a lifecycle to a resolution, enforcing valid transitions.

## Domain model

New entity `Claim`, linked to the existing `Policy`:

| Field | Type | Notes |
|---|---|---|
| Id | int | PK |
| PolicyId | int | FK → Policy |
| IncidentDate | DateOnly | when the incident occurred |
| Description | string | what happened |
| ClaimedAmount | decimal | amount requested by claimant |
| ApprovedAmount | decimal? | null until approved |
| Status | ClaimStatus | see below |
| ResolutionNotes | string? | reason for approval/rejection |
| CreatedAt | DateTime | set on filing |
| LastUpdatedAt | DateTime | set on each transition |

`ClaimStatus` enum: `Submitted`, `UnderReview`, `Approved`, `Rejected`.

## State machine

Allowed transitions (everything else → 409 Conflict):

```
Submitted  → UnderReview
UnderReview → Approved   (requires ApprovedAmount, 0 < amount <= ClaimedAmount)
UnderReview → Rejected   (requires ResolutionNotes)
```

`Approved` and `Rejected` are terminal states — no transitions out.

The allowed-transition logic lives in ONE place in `ClaimService` (a set/map of valid
`(from, to)` pairs) so the rule is defined once, not duplicated per endpoint.

## Cross-module rule

Filing a claim validates the referenced policy:
- Policy not found → 404
- Policy exists but `Status != Active` → 409 (can't claim on a cancelled policy)

## API (ClaimsController, route `api/claims`)

| Method + path | Transition / action | Body | Success |
|---|---|---|---|
| POST /api/claims | file a claim | policyId, incidentDate, description, claimedAmount | 201 |
| GET /api/claims/{id} | fetch one | — | 200 |
| GET /api/claims?policyId={id} | list (optional filter) | — | 200 |
| POST /api/claims/{id}/start-review | Submitted → UnderReview | — | 200 |
| POST /api/claims/{id}/approve | UnderReview → Approved | approvedAmount | 200 |
| POST /api/claims/{id}/reject | UnderReview → Rejected | resolutionNotes | 200 |

Distinct action endpoints (not a generic `PUT /status`) so each transition's required
data is explicit — consistent with the existing `/quotes/{id}/accept` pattern.

## Reuse / structure

- Follows existing layout: `Models/`, `Dtos/`, `Services/`, `Controllers/`.
- Reuses `NotFoundException` / `ConflictException` and the global exception middleware.
- New EF migration for the `Claims` table.
- `IClaimService` registered `Scoped` (depends on `AppDbContext`).

## Testing

xUnit tests focused on the state machine:
- each legal transition succeeds and updates status
- each illegal transition throws `ConflictException`
- approve requires a valid `ApprovedAmount` (> 0, ≤ ClaimedAmount)
- reject requires `ResolutionNotes`
- filing against a non-active/missing policy fails appropriately

## Out of scope (deliberately deferred)

- **SignalR real-time** claim-status updates — planned as the next dedicated slice so
  real-time is learned on its own.
- Documents/attachments, payments, multi-reviewer workflow, audit history.
