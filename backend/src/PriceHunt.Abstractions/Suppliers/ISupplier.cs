using PriceHunt.Dto.Search;

namespace PriceHunt.Abstractions.Suppliers;

public interface ISupplier
{
    string Code { get; }
    string Name { get; }
    Task<decimal> GetPriceAsync(SearchRequestDto request, CancellationToken cancellationToken);
}
