namespace Servicelogg.Api.Data.Seed;

public class SeedOptions
{
    public const string SectionName = "Seed";

    // Deletes problems, handover notes and passenger messages at start and seeds them again from now.
    public bool ResetDemoData { get; set; }
}
