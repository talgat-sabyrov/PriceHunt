using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Suppliers;

public class UnresponsiveSupplier : SupplierBase
{
    public UnresponsiveSupplier(string code, string name) : base(code, name)
    {
    }

    public override async Task<decimal> GetPriceAsync(SearchRequestDto request, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }
}
