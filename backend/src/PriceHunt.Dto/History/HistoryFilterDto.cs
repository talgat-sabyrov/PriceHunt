namespace PriceHunt.Dto.History;

public class HistoryFilterDto
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public List<string>? Suppliers { get; set; }
    public string? FromLocation { get; set; }
    public string? ToLocation { get; set; }
    public bool IncludeFailed { get; set; }
    public string SortBy { get; set; } = "date";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
