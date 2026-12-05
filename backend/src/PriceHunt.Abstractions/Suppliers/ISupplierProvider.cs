namespace PriceHunt.Abstractions.Suppliers;

public interface ISupplierProvider
{
    IReadOnlyList<ISupplier> GetAll();
    IReadOnlyList<ISupplier> Resolve(IEnumerable<string>? codes);
}
