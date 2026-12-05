using PriceHunt.Dto.Search;

namespace PriceHunt.Abstractions.Persistence;

public interface ISearchRepository
{
    Task<Guid> CreateAsync(SearchRequestDto request, IEnumerable<string> supplierCodes, CancellationToken cancellationToken);

    Task AddResponseAsync(Guid searchId, SupplierResponseRecord response, CancellationToken cancellationToken);

    Task FinishAsync(Guid searchId, SearchStatus status, CancellationToken cancellationToken);
}

public record SupplierResponseRecord(
    string SupplierCode,
    string SupplierName,
    SupplierOutcome Outcome,
    decimal? Price,
    int? ResponseTimeMs,
    string? Error,
    DateTime Timestamp);
