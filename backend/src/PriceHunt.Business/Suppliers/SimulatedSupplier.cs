using Microsoft.Extensions.Options;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Options;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Suppliers;

public class SimulatedSupplier : SupplierBase
{
    private readonly decimal _basePrice;

    public SimulatedSupplier(string code, string name, decimal basePrice, IOptions<SupplierSimulationOptions> options)
        : base(code, name)
    {
        _basePrice = basePrice;
        Options = options.Value;
    }

    protected SupplierSimulationOptions Options { get; }

    public override async Task<decimal> GetPriceAsync(SearchRequestDto request, CancellationToken cancellationToken)
    {
        var delay = Random.Shared.Next(Options.MinDelayMs, Options.MaxDelayMs + 1);
        await Task.Delay(delay, cancellationToken);

        BeforeRespond();

        return CalculatePrice(request);
    }

    protected virtual void BeforeRespond()
    {
    }

    private decimal CalculatePrice(SearchRequestDto request)
    {
        var days = Math.Max(1, request.ToDate.DayNumber - request.FromDate.DayNumber + 1);
        var dayFactor = 1 + Math.Min(days, 30) * 0.01m;
        var noise = 0.8m + (decimal)Random.Shared.NextDouble() * 0.5m;

        return Math.Round(_basePrice * dayFactor * noise, 2);
    }
}
