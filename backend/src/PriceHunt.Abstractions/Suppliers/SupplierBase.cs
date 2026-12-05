using PriceHunt.Dto.Search;

namespace PriceHunt.Abstractions.Suppliers;

public abstract class SupplierBase : ISupplier
{
    protected SupplierBase(string code, string name)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; }
    public string Name { get; }

    public abstract Task<decimal> GetPriceAsync(SearchRequestDto request, CancellationToken cancellationToken);
}
