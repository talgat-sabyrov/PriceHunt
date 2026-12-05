using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Abstractions.Validation;
using PriceHunt.Business.Options;
using PriceHunt.Business.Suppliers;
using PriceHunt.Business.Validation;

namespace PriceHunt.Business;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SearchOptions>(configuration.GetSection(SearchOptions.SectionName));
        services.Configure<SupplierSimulationOptions>(configuration.GetSection(SupplierSimulationOptions.SectionName));

        AddSupplier(services, (o) => new SimulatedSupplier("SWIFT", "SwiftShip", 120m, o));
        AddSupplier(services, (o) => new SimulatedSupplier("BLUE", "BlueCargo", 105m, o));
        AddSupplier(services, (o) => new SimulatedSupplier("PARCEL", "ParcelPro", 135m, o));
        AddSupplier(services, (o) => new SimulatedSupplier("OCEAN", "OceanLine", 90m, o));
        AddSupplier(services, (o) => new SimulatedSupplier("FAST", "FastFreight", 150m, o));
        AddSupplier(services, (o) => new UnreliableSupplier("TRANS", "TransGlobal", 100m, o));
        services.AddSingleton<ISupplier>(new UnresponsiveSupplier("NORTH", "NorthStar Logistics"));

        services.AddSingleton<ISupplierProvider, SupplierProvider>();
        services.AddSingleton<ISearchRequestValidator, SearchRequestValidator>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }

    private static void AddSupplier(IServiceCollection services, Func<IOptions<SupplierSimulationOptions>, ISupplier> factory)
    {
        services.AddSingleton(sp => factory(sp.GetRequiredService<IOptions<SupplierSimulationOptions>>()));
    }
}
