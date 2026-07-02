using Microsoft.ML.Data;

namespace PolicyQuoting.Api.Fraud;

// The model's input schema. ML.NET works with float features. These same fields are
// produced both when generating synthetic training rows and when scoring a real claim,
// so the model sees consistent inputs.
public class FraudFeatures
{
    public float ClaimedAmount { get; set; }
    public float ClaimToVehicleValueRatio { get; set; }
    public float DaysPolicyToIncident { get; set; }
    public float DaysIncidentToFiling { get; set; }
    public float DriverAge { get; set; }

    // The label: true = fraudulent. Only populated for training data; ignored at
    // prediction time. Named "Label" so the trainer picks it up by convention.
    [ColumnName("Label")]
    public bool IsFraud { get; set; }
}
