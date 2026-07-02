using Microsoft.ML;

namespace PolicyQuoting.Api.Fraud;

// Loads the trained model once and scores claims. Registered as a singleton because
// loading a model is expensive and the loaded model is immutable.
//
// ML.NET's PredictionEngine is NOT thread-safe, so a singleton shared across concurrent
// requests must guard it. Here we use a simple lock, which is fine at this scale. For
// high throughput you'd instead use Microsoft.Extensions.ML's PredictionEnginePool.
public class FraudScorer : IFraudScorer
{
    private readonly PredictionEngine<FraudFeatures, FraudPrediction> _engine;
    private readonly object _gate = new();

    public FraudScorer(string modelPath, ILogger<FraudScorer>? logger = null)
    {
        var ml = new MLContext();
        var model = ml.Model.Load(modelPath, out _);
        _engine = ml.Model.CreatePredictionEngine<FraudFeatures, FraudPrediction>(model);
        logger?.LogInformation("Fraud model loaded from {Path}.", modelPath);
    }

    public FraudAssessment Score(FraudFeatures features)
    {
        FraudPrediction prediction;
        lock (_gate)
        {
            prediction = _engine.Predict(features);
        }

        return FraudAssessment.FromScore(prediction.Probability);
    }
}
