namespace PriceHunt.Dto.Search;

public class SearchUpdateDto
{
    public SearchUpdateType Type { get; set; }
    public Guid SearchId { get; set; }
    public int TotalSuppliers { get; set; }
    public int Responded { get; set; }
    public string? SupplierCode { get; set; }
    public string? SupplierName { get; set; }
    public decimal? Price { get; set; }
    public int? ResponseTimeMs { get; set; }
    public string? Error { get; set; }
    public SearchStatus Status { get; set; }
}
