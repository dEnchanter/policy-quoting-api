using Microsoft.ML.Data;

namespace PolicyQuoting.Api.Fraud;

// The model's output schema. ML.NET binary classifiers emit these standard columns.
public class FraudPrediction
{
    [ColumnName("PredictedLabel")]
    public bool IsFraud { get; set; }

    // Calibrated probability in [0, 1] that the claim is fraudulent.
    public float Probability { get; set; }

    // Raw model score (pre-calibration); kept for completeness.
    public float Score { get; set; }
}
