using Microsoft.Extensions.Options;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Options;

namespace PriceHunt.Business.Suppliers;

public class UnreliableSupplier : SimulatedSupplier
{
    public UnreliableSupplier(string code, string name, decimal basePrice, IOptions<SupplierSimulationOptions> options)
        : base(code, name, basePrice, options)
    {
    }

    protected override void BeforeRespond()
    {
        if (Random.Shared.NextDouble() < Options.FailureRate)
            throw new SupplierException(Code, "Supplier returned an internal error");
    }
}
