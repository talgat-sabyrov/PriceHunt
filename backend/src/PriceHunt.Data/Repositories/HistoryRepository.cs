using Microsoft.EntityFrameworkCore;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Data.Entities;
using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;
using PriceHunt.Dto.Search;

namespace PriceHunt.Data.Repositories;

public class HistoryRepository : IHistoryRepository
{
    private const int MaxPageSize = 100;

    private readonly IDbContextFactory<PriceHuntDbContext> _contextFactory;

    public HistoryRepository(IDbContextFactory<PriceHuntDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<PagedResultDto<HistoryRowDto>> GetAsync(HistoryFilterDto filter, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.SupplierResponses.AsNoTracking().AsQueryable();

        if (!filter.IncludeFailed)
            query = query.Where(x => x.Outcome == SupplierOutcome.Success);

        if (filter.StartDate.HasValue)
        {
            var start = filter.StartDate.Value.Date;
            query = query.Where(x => x.Timestamp >= start);
        }

        if (filter.EndDate.HasValue)
        {
            var end = filter.EndDate.Value.Date.AddDays(1);
            query = query.Where(x => x.Timestamp < end);
        }

        if (filter.Suppliers is { Count: > 0 })
            query = query.Where(x => filter.Suppliers.Contains(x.SupplierCode));

        if (!string.IsNullOrWhiteSpace(filter.FromLocation))
        {
            var from = filter.FromLocation.Trim().ToLower();
            query = query.Where(x => x.Search.FromLocation.ToLower().Contains(from));
        }

        if (!string.IsNullOrWhiteSpace(filter.ToLocation))
        {
            var to = filter.ToLocation.Trim().ToLower();
            query = query.Where(x => x.Search.ToLocation.ToLower().Contains(to));
        }

        var total = await query.CountAsync(cancellationToken);

        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);
        var page = Math.Max(1, filter.Page);

        var items = await ApplySort(query, filter.SortBy, filter.SortDirection)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new HistoryRowDto
            {
                Id = x.Id,
                SearchId = x.SearchId,
                Date = x.Timestamp,
                FromLocation = x.Search.FromLocation,
                ToLocation = x.Search.ToLocation,
                TravelFrom = x.Search.FromDate,
                TravelTo = x.Search.ToDate,
                SupplierCode = x.SupplierCode,
                SupplierName = x.SupplierName,
                Price = x.Price,
                ResponseTimeMs = x.ResponseTimeMs,
                Outcome = x.Outcome
            })
            .ToListAsync(cancellationToken);

        return new PagedResultDto<HistoryRowDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    private static IQueryable<SupplierResponseEntity> ApplySort(IQueryable<SupplierResponseEntity> query, string? sortBy, string? direction)
    {
        var desc = string.Equals(direction, "desc", StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<SupplierResponseEntity> ordered = sortBy?.ToLowerInvariant() switch
        {
            "route" => desc
                ? query.OrderByDescending(x => x.Search.FromLocation).ThenByDescending(x => x.Search.ToLocation)
                : query.OrderBy(x => x.Search.FromLocation).ThenBy(x => x.Search.ToLocation),
            "supplier" => desc ? query.OrderByDescending(x => x.SupplierName) : query.OrderBy(x => x.SupplierName),
            "price" => desc ? query.OrderByDescending(x => x.Price) : query.OrderBy(x => x.Price),
            "responsetime" => desc ? query.OrderByDescending(x => x.ResponseTimeMs) : query.OrderBy(x => x.ResponseTimeMs),
            _ => desc ? query.OrderByDescending(x => x.Timestamp) : query.OrderBy(x => x.Timestamp)
        };

        // stable paging when the main key has duplicates
        return ordered.ThenBy(x => x.Id);
    }
}
