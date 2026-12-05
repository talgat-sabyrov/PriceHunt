namespace PriceHunt.Business.Options;

public class SupplierSimulationOptions
{
    public const string SectionName = "SupplierSimulation";

    public int MinDelayMs { get; set; } = 500;
    public int MaxDelayMs { get; set; } = 5000;
    public double FailureRate { get; set; } = 0.3;
}
