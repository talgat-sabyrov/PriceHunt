using Microsoft.EntityFrameworkCore;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Data.Entities;
using PriceHunt.Dto.Search;

namespace PriceHunt.Data.Repositories;

public class SearchRepository : ISearchRepository
{
    private readonly IDbContextFactory<PriceHuntDbContext> _contextFactory;

    public SearchRepository(IDbContextFactory<PriceHuntDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Guid> CreateAsync(SearchRequestDto request, IEnumerable<string> supplierCodes, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var search = new SearchEntity
        {
            Id = Guid.NewGuid(),
            FromLocation = request.FromLocation.Trim(),
            ToLocation = request.ToLocation.Trim(),
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Suppliers = supplierCodes.ToList(),
            CreatedAt = DateTime.UtcNow,
            Status = SearchStatus.Running
        };

        db.Searches.Add(search);
        await db.SaveChangesAsync(cancellationToken);
        return search.Id;
    }

    public async Task AddResponseAsync(Guid searchId, SupplierResponseRecord response, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        db.SupplierResponses.Add(new SupplierResponseEntity
        {
            Id = Guid.NewGuid(),
            SearchId = searchId,
            SupplierCode = response.SupplierCode,
            SupplierName = response.SupplierName,
            Outcome = response.Outcome,
            Price = response.Price,
            ResponseTimeMs = response.ResponseTimeMs,
            Error = response.Error,
            Timestamp = response.Timestamp
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task FinishAsync(Guid searchId, SearchStatus status, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        await db.Searches
            .Where(x => x.Id == searchId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.FinishedAt, DateTime.UtcNow), cancellationToken);
    }
}
