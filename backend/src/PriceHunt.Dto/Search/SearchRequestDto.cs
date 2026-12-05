namespace PriceHunt.Dto.Search;

public class SearchRequestDto
{
    public string FromLocation { get; set; } = string.Empty;
    public string ToLocation { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public List<string> Suppliers { get; set; } = new();
}
