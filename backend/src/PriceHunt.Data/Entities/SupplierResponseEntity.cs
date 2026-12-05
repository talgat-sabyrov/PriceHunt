using PriceHunt.Dto.Search;

namespace PriceHunt.Data.Entities;

public class SupplierResponseEntity
{
    public Guid Id { get; set; }
    public Guid SearchId { get; set; }
    public string SupplierCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public SupplierOutcome Outcome { get; set; }
    public decimal? Price { get; set; }
    public int? ResponseTimeMs { get; set; }
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; }

    public SearchEntity Search { get; set; } = null!;
}
