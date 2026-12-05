using Microsoft.Extensions.Options;
using Moq;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Options;
using PriceHunt.Business.Suppliers;
using PriceHunt.Business.Tests.Helpers;

namespace PriceHunt.Business.Tests.Suppliers;

public class SupplierProviderTests
{
    private static SupplierProvider CreateProvider(params string[] codes) =>
        new(codes.Select(c => TestData.FakeSupplier(c)).ToList());

    [Fact]
    public void GetAll_returns_every_supplier()
    {
        var provider = CreateProvider("A", "B", "C");

        Assert.Equal(new[] { "A", "B", "C" }, provider.GetAll().Select(s => s.Code));
    }

    [Fact]
    public void Resolve_with_null_codes_returns_all_suppliers()
    {
        var provider = CreateProvider("A", "B");

        Assert.Equal(2, provider.Resolve(null).Count);
    }

    [Fact]
    public void Resolve_with_empty_codes_returns_all_suppliers()
    {
        var provider = CreateProvider("A", "B");

        Assert.Equal(2, provider.Resolve(Array.Empty<string>()).Count);
    }

    [Fact]
    public void Resolve_returns_only_requested_suppliers_ignoring_case()
    {
        var provider = CreateProvider("A", "B", "C");

        var resolved = provider.Resolve(new[] { "b", "C" });

        Assert.Equal(new[] { "B", "C" }, resolved.Select(s => s.Code));
    }

    [Fact]
    public void Resolve_with_only_unknown_codes_returns_nothing()
    {
        var provider = CreateProvider("A");

        Assert.Empty(provider.Resolve(new[] { "ZZZ" }));
    }
}

public class SimulatedSupplierTests
{
    private static IOptions<SupplierSimulationOptions> NoDelayOptions(double failureRate = 0) =>
        Microsoft.Extensions.Options.Options.Create(new SupplierSimulationOptions { MinDelayMs = 0, MaxDelayMs = 0, FailureRate = failureRate });

    [Fact]
    public async Task Price_is_around_base_price_and_rounded_to_cents()
    {
        var supplier = new SimulatedSupplier("S", "Simulated", 100m, NoDelayOptions());
        var request = Helpers.TestData.ValidRequest();
        request.ToDate = request.FromDate; // one day

        var price = await supplier.GetPriceAsync(request, CancellationToken.None);

        // base * 1.01 (one day) * noise in [0.8, 1.3)
        Assert.InRange(price, 80.80m, 131.31m);
        Assert.Equal(Math.Round(price, 2), price);
    }

    [Fact]
    public async Task Cancelled_token_stops_the_delay()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new SupplierSimulationOptions { MinDelayMs = 10_000, MaxDelayMs = 10_000 });
        var supplier = new SimulatedSupplier("S", "Simulated", 100m, options);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            supplier.GetPriceAsync(Helpers.TestData.ValidRequest(), cts.Token));
    }

    [Fact]
    public async Task Unreliable_supplier_always_fails_at_failure_rate_one()
    {
        var supplier = new UnreliableSupplier("TRANS", "TransGlobal", 100m, NoDelayOptions(failureRate: 1.0));

        var ex = await Assert.ThrowsAsync<SupplierException>(() =>
            supplier.GetPriceAsync(Helpers.TestData.ValidRequest(), CancellationToken.None));

        Assert.Equal("TRANS", ex.SupplierCode);
        Assert.Equal("Supplier returned an internal error", ex.Message);
    }

    [Fact]
    public async Task Unreliable_supplier_never_fails_at_failure_rate_zero()
    {
        var supplier = new UnreliableSupplier("TRANS", "TransGlobal", 100m, NoDelayOptions(failureRate: 0));

        var price = await supplier.GetPriceAsync(Helpers.TestData.ValidRequest(), CancellationToken.None);

        Assert.True(price > 0);
    }

    [Fact]
    public async Task Unresponsive_supplier_only_stops_when_cancelled()
    {
        var supplier = new UnresponsiveSupplier("NORTH", "NorthStar Logistics");
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            supplier.GetPriceAsync(Helpers.TestData.ValidRequest(), cts.Token));
    }
}
