using PriceHunt.Dto.Search;

namespace PriceHunt.Data.Entities;

public class SearchEntity
{
    public Guid Id { get; set; }
    public string FromLocation { get; set; } = string.Empty;
    public string ToLocation { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public List<string> Suppliers { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public SearchStatus Status { get; set; }

    public List<SupplierResponseEntity> Responses { get; set; } = new();
}
