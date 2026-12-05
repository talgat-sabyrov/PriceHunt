using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Data.Repositories;

namespace PriceHunt.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddDataLayer(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<PriceHuntDbContext>(options => options.UseSqlite(connectionString));

        services.AddSingleton<ISearchRepository, SearchRepository>();
        services.AddSingleton<IHistoryRepository, HistoryRepository>();

        return services;
    }
}
