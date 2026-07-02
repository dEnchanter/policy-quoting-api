using PolicyQuoting.Api.Fraud;
using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Tests;

public class FraudModelTests
{
    [Theory]
    [InlineData(0.0, FraudRisk.Low)]
    [InlineData(0.39, FraudRisk.Low)]
    [InlineData(0.4, FraudRisk.Medium)]
    [InlineData(0.69, FraudRisk.Medium)]
    [InlineData(0.7, FraudRisk.High)]
    [InlineData(1.0, FraudRisk.High)]
    public void BandFor_MapsScoreToRiskLevel(double score, FraudRisk expected)
    {
        Assert.Equal(expected, FraudAssessment.BandFor(score));
    }

    [Fact]
    public void TrainedModel_ScoresFraudulentPatternHigherThanCleanPattern()
    {
        // Train a real model to a temp file, then load it and compare two claims.
        var modelPath = Path.Combine(Path.GetTempPath(), $"fraud-test-{Guid.NewGuid():N}.zip");
        try
        {
            FraudModelTrainer.Train(modelPath);
            var scorer = new FraudScorer(modelPath);

            // Matches the synthetic fraud pattern: high claim-to-value ratio, incident
            // right after the policy started, long delay before filing.
            var fraudulent = new FraudFeatures
            {
                ClaimedAmount = 18000,
                ClaimToVehicleValueRatio = 1.4f,
                DaysPolicyToIncident = 5,
                DaysIncidentToFiling = 110,
                DriverAge = 40
            };

            // The opposite on every meaningful axis.
            var clean = new FraudFeatures
            {
                ClaimedAmount = 800,
                ClaimToVehicleValueRatio = 0.1f,
                DaysPolicyToIncident = 300,
                DaysIncidentToFiling = 2,
                DriverAge = 40
            };

            var fraudScore = scorer.Score(fraudulent).Score;
            var cleanScore = scorer.Score(clean).Score;

            Assert.True(fraudScore > cleanScore,
                $"Expected fraudulent ({fraudScore:F3}) to score higher than clean ({cleanScore:F3}).");
        }
        finally
        {
            if (File.Exists(modelPath)) File.Delete(modelPath);
        }
    }
}
