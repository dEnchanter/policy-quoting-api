using PolicyQuoting.Api.Models;

namespace PolicyQuoting.Api.Fraud;

// The result of scoring a claim: the probability plus its banded risk level.
public record FraudAssessment(double Score, FraudRisk Risk)
{
    // Band a probability in [0, 1] into Low / Medium / High.
    public static FraudRisk BandFor(double score) => score switch
    {
        < 0.4 => FraudRisk.Low,
        < 0.7 => FraudRisk.Medium,
        _ => FraudRisk.High
    };

    public static FraudAssessment FromScore(double score) => new(score, BandFor(score));
}
