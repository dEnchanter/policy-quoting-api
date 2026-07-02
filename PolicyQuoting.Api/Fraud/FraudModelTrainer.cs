using Microsoft.ML;

namespace PolicyQuoting.Api.Fraud;

// Produces the fraud model. Because we have no real labeled claims, we synthesise a
// training set whose fraud label follows a hidden pattern plus noise, then train a real
// ML.NET classifier on it. In a production system this class would instead read
// historical, investigated claims — everything downstream (the pipeline, save/load,
// scoring) stays the same. That is the value of separating training from serving.
public static class FraudModelTrainer
{
    private const int TrainingRows = 5000;
    private const int Seed = 42;

    // Names of the feature columns fed to the trainer.
    public static readonly string[] FeatureColumns =
    {
        nameof(FraudFeatures.ClaimedAmount),
        nameof(FraudFeatures.ClaimToVehicleValueRatio),
        nameof(FraudFeatures.DaysPolicyToIncident),
        nameof(FraudFeatures.DaysIncidentToFiling),
        nameof(FraudFeatures.DriverAge)
    };

    // Trains and saves the model only if the file is missing. Deterministic (fixed
    // seeds), so first run always produces the same model.
    public static void EnsureModelExists(string modelPath, ILogger? logger = null)
    {
        if (File.Exists(modelPath))
        {
            return;
        }

        Train(modelPath, logger);
    }

    public static void Train(string modelPath, ILogger? logger = null)
    {
        var ml = new MLContext(seed: 0);
        var rows = GenerateSyntheticData();
        var data = ml.Data.LoadFromEnumerable(rows);

        // Hold out 20% to evaluate how well the model generalises.
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2, seed: 0);

        var pipeline = ml.Transforms
            .Concatenate("Features", FeatureColumns)
            // Features are on wildly different scales (amount in thousands vs ratio 0-1.5);
            // normalising helps the linear trainer converge.
            .Append(ml.Transforms.NormalizeMinMax("Features"))
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(
                labelColumnName: "Label", featureColumnName: "Features"));

        var model = pipeline.Fit(split.TrainSet);

        var metrics = ml.BinaryClassification.Evaluate(
            model.Transform(split.TestSet), labelColumnName: "Label");
        logger?.LogInformation(
            "Fraud model trained. AUC={Auc:F3} Accuracy={Acc:F3} F1={F1:F3}",
            metrics.AreaUnderRocCurve, metrics.Accuracy, metrics.F1Score);

        var directory = Path.GetDirectoryName(modelPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        ml.Model.Save(model, data.Schema, modelPath);
        logger?.LogInformation("Fraud model saved to {Path}.", modelPath);
    }

    // Builds labelled rows. Fraud propensity rises with the claim-to-value ratio, with
    // incidents that happen soon after the policy starts, and with long delays between
    // incident and filing. Noise keeps the classes from being perfectly separable.
    // DriverAge is intentionally irrelevant — the model should learn to discount it.
    private static List<FraudFeatures> GenerateSyntheticData()
    {
        var rng = new Random(Seed);
        var rows = new List<FraudFeatures>(TrainingRows);

        for (var i = 0; i < TrainingRows; i++)
        {
            var ratio = rng.NextDouble() * 1.5;                 // 0 .. 1.5
            var daysPolicyToIncident = rng.Next(0, 366);        // 0 .. 365
            var daysIncidentToFiling = rng.Next(0, 121);        // 0 .. 120
            var driverAge = rng.Next(18, 81);                   // 18 .. 80
            var claimedAmount = 200 + rng.NextDouble() * 19_800;

            var ratioComponent = Math.Min(ratio / 1.5, 1.0);
            var earlyComponent = 1.0 - daysPolicyToIncident / 365.0;
            var delayComponent = daysIncidentToFiling / 120.0;

            var propensity = 0.5 * ratioComponent + 0.3 * earlyComponent + 0.2 * delayComponent;
            var noise = (rng.NextDouble() - 0.5) * 0.4;         // +/- 0.2
            var isFraud = propensity + noise > 0.6;

            rows.Add(new FraudFeatures
            {
                ClaimedAmount = (float)claimedAmount,
                ClaimToVehicleValueRatio = (float)ratio,
                DaysPolicyToIncident = daysPolicyToIncident,
                DaysIncidentToFiling = daysIncidentToFiling,
                DriverAge = driverAge,
                IsFraud = isFraud
            });
        }

        return rows;
    }
}
