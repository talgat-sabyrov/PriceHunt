using PriceHunt.Dto.Search;

namespace PriceHunt.Dto.History;

public class HistoryRowDto
{
    public Guid Id { get; set; }
    public Guid SearchId { get; set; }
    public DateTime Date { get; set; }
    public string FromLocation { get; set; } = string.Empty;
    public string ToLocation { get; set; } = string.Empty;
    public DateOnly TravelFrom { get; set; }
    public DateOnly TravelTo { get; set; }
    public string SupplierCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public int? ResponseTimeMs { get; set; }
    public SupplierOutcome Outcome { get; set; }
}
