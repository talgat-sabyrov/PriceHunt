namespace PriceHunt.Business.Options;

public class SearchOptions
{
    public const string SectionName = "Search";

    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(6);
}
