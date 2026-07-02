# ML.NET fraud scoring module — design spec

Date: 2026-07-02
Status: Approved, ready to implement

The fifth slice. Adds a machine-learned fraud risk score to claims, computed at
file-time and shown to reviewers. Teaches the full ML.NET workflow: generate/load data
→ featurize → train → evaluate → save → load → predict.

## The honest constraint

Fraud detection is supervised binary classification, but we have no labeled fraud
history. So we **generate a synthetic labeled dataset** (a hidden fraud pattern + noise,
fixed seed) and train a real ML.NET classifier on it. The point is the mechanics of the
ML.NET pipeline, not real-world accuracy.

## Package

`Microsoft.ML` (core; logistic regression lives here). Vulnerability-checked on add.

## Domain additions

`Claim` gains:
- `FraudScore` (double?) — model probability in [0, 1], set at file-time.
- `FraudRisk` (enum `FraudRisk` { Low, Medium, High }) — banded from the score.

New migration `AddFraudScore`.

## ML pieces (Fraud/ folder)

- `FraudFeatures` — model input schema (float fields ML.NET expects):
  `ClaimedAmount`, `ClaimToVehicleValueRatio`, `DaysPolicyToIncident`,
  `DaysIncidentToFiling`, `DriverAge`.
- `FraudPrediction` — model output: `Probability`, `PredictedLabel`.
- `FraudRisk` enum + `FraudAssessment` record { double Score, FraudRisk Risk }.
- `FraudModelTrainer` — generates synthetic labeled rows (fixed `Random` seed), builds
  pipeline (`Concatenate` features → `SdcaLogisticRegression`), trains, logs eval
  metrics (AUC, accuracy), saves `fraud-model.zip`. `EnsureModelExists(path)` trains
  only if the file is absent.
- `IFraudScorer` / `FraudScorer` — singleton; loads the model once (expensive; the
  prediction engine is pooled/thread-safe), maps probability to a risk band, returns a
  `FraudAssessment`.

### Synthetic fraud pattern (what the model should learn)

Higher fraud propensity when: claim-to-vehicle-value ratio is high, the incident
happens soon after the policy starts, and filing is long after the incident. Label is
that propensity thresholded with added noise, so the relationship is learnable but not
perfectly separable.

### Risk bands

`Low` < 0.4 ≤ `Medium` < 0.7 ≤ `High`.

## Feature extraction

At file-time, derive features from the claim + its policy chain (needs the policy loaded
with `Quote.Vehicle` and `Quote.Customer`):
- `ClaimedAmount` — request value
- `ClaimToVehicleValueRatio` = ClaimedAmount / Vehicle.Value
- `DaysPolicyToIncident` = IncidentDate − Policy.EffectiveDate
- `DaysIncidentToFiling` = today − IncidentDate
- `DriverAge` — from Customer.DateOfBirth

## Scoring flow

`ClaimService.FileClaimAsync`: build features → `_fraudScorer.Score(features)` → store
`FraudScore` + `FraudRisk` on the claim → SaveChanges → notify. The score is captured at
filing.

## Visibility (reviewers only)

`ClaimResponse` includes the fraud fields only when the caller is a Reviewer;
policyholders never see a score on their own claim. `ClaimsController` injects
`ICurrentUser` and passes an `includeFraud` flag to `ClaimResponse.FromEntity`.

## Wiring (Program.cs)

- `FraudModelTrainer.EnsureModelExists(path)` at startup (trains synthetic if missing).
- Register `IFraudScorer` as a singleton.
- `fraud-model.zip` is **gitignored**, regenerated deterministically on first run.

## Testing

- Unit: a clearly-fraudulent feature vector scores higher than a clearly-clean one
  (model learned the pattern direction); risk-band mapping boundaries.
- Unit: `ClaimService` populates `FraudScore`/`FraudRisk` at file-time (fake scorer, so
  tests don't load the model).
- Manual: reviewer sees scores in claim responses; policyholder sees none.

## Out of scope (deliberately deferred)

- Real training data, retraining pipeline, model versioning/registry, drift monitoring
  (MLOps) — noted in code where the trainer/scorer would plug into that.
- Explainability (why a claim scored high), feature scaling/normalization tuning,
  alternative algorithms (FastTree, etc.).
- Pushing high-risk alerts to reviewers via SignalR (natural follow-on, not now).
