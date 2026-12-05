using PriceHunt.Abstractions.Suppliers;

namespace PriceHunt.Business.Suppliers;

public class SupplierProvider : ISupplierProvider
{
    private readonly IReadOnlyList<ISupplier> _suppliers;

    public SupplierProvider(IEnumerable<ISupplier> suppliers)
    {
        _suppliers = suppliers.ToList();
    }

    public IReadOnlyList<ISupplier> GetAll() => _suppliers;

    public IReadOnlyList<ISupplier> Resolve(IEnumerable<string>? codes)
    {
        var requested = codes?.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (requested is null || requested.Count == 0)
            return _suppliers;

        return _suppliers.Where(s => requested.Contains(s.Code)).ToList();
    }
}
