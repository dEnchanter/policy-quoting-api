using PolicyQuoting.Api.Fraud;

namespace PolicyQuoting.Api.Tests;

// Returns a fixed fraud score so ClaimService tests don't need to load a real model.
public class FakeFraudScorer : IFraudScorer
{
    private readonly double _score;

    public FakeFraudScorer(double score = 0.2) => _score = score;

    public FraudAssessment Score(FraudFeatures features) => FraudAssessment.FromScore(_score);
}
