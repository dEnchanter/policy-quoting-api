namespace PolicyQuoting.Api.Fraud;

public interface IFraudScorer
{
    FraudAssessment Score(FraudFeatures features);
}
