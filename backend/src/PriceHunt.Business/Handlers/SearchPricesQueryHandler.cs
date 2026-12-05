using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Options;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Handlers;

public class SearchPricesQueryHandler : IStreamRequestHandler<SearchPricesQuery, SearchUpdateDto>
{
    private readonly ISupplierProvider _suppliers;
    private readonly ISearchRepository _repository;
    private readonly SearchOptions _options;
    private readonly ILogger<SearchPricesQueryHandler> _logger;

    public SearchPricesQueryHandler(
        ISupplierProvider suppliers,
        ISearchRepository repository,
        IOptions<SearchOptions> options,
        ILogger<SearchPricesQueryHandler> logger)
    {
        _suppliers = suppliers;
        _repository = repository;
        _options = options.Value;
        _logger = logger;
    }

    public async IAsyncEnumerable<SearchUpdateDto> Handle(
        SearchPricesQuery query,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = query.Request;
        var suppliers = _suppliers.Resolve(request.Suppliers);
        var searchId = await _repository.CreateAsync(request, suppliers.Select(s => s.Code), cancellationToken);

        _logger.LogInformation("Search {SearchId} started: {From} -> {To}, {Count} suppliers",
            searchId, request.FromLocation, request.ToLocation, suppliers.Count);

        using var timeoutCts = new CancellationTokenSource(_options.MaxDuration);
        using var searchCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        var channel = Channel.CreateUnbounded<SupplierResponseRecord>(new UnboundedChannelOptions { SingleReader = true });
        var pending = suppliers.ToDictionary(s => s.Code);
        var finished = false;

        var workers = suppliers
            .Select(s => QuerySupplierAsync(s, request, channel.Writer, searchCts.Token))
            .ToArray();
        _ = Task.WhenAll(workers).ContinueWith(_ => channel.Writer.TryComplete(), TaskScheduler.Default);

        try
        {
            yield return new SearchUpdateDto
            {
                Type = SearchUpdateType.Started,
                SearchId = searchId,
                TotalSuppliers = suppliers.Count,
                Status = SearchStatus.Running
            };

            while (await WaitForNextAsync(channel.Reader, searchCts.Token))
            {
                while (channel.Reader.TryRead(out var response))
                {
                    pending.Remove(response.SupplierCode);

                    // a slow db write shouldn't be cut off by the search timeout
                    await _repository.AddResponseAsync(searchId, response, CancellationToken.None);

                    yield return ToUpdate(searchId, suppliers.Count, suppliers.Count - pending.Count, response);
                }
            }

            var status = cancellationToken.IsCancellationRequested ? SearchStatus.Cancelled
                : pending.Count > 0 ? SearchStatus.TimedOut
                : SearchStatus.Completed;

            await FinishAsync(searchId, status, pending.Values);
            finished = true;

            yield return new SearchUpdateDto
            {
                Type = SearchUpdateType.Finished,
                SearchId = searchId,
                TotalSuppliers = suppliers.Count,
                Responded = suppliers.Count - pending.Count,
                Status = status
            };
        }
        finally
        {
            // stops whatever suppliers are still running
            searchCts.Cancel();

            if (!finished)
                await FinishAsync(searchId, SearchStatus.Cancelled, pending.Values);
        }
    }

    private async Task QuerySupplierAsync(
        ISupplier supplier,
        SearchRequestDto request,
        ChannelWriter<SupplierResponseRecord> writer,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var price = await supplier.GetPriceAsync(request, cancellationToken);
            writer.TryWrite(new SupplierResponseRecord(
                supplier.Code, supplier.Name, SupplierOutcome.Success, price,
                (int)sw.ElapsedMilliseconds, null, DateTime.UtcNow));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // timed out or cancelled - recorded as NoResponse when the search finishes
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Supplier {Supplier} failed", supplier.Code);
            writer.TryWrite(new SupplierResponseRecord(
                supplier.Code, supplier.Name, SupplierOutcome.Failed, null,
                (int)sw.ElapsedMilliseconds, ex.Message, DateTime.UtcNow));
        }
    }

    private async Task FinishAsync(Guid searchId, SearchStatus status, IEnumerable<ISupplier> notResponded)
    {
        try
        {
            var reason = status == SearchStatus.Cancelled ? "Search cancelled" : "No response within time limit";
            foreach (var supplier in notResponded)
            {
                await _repository.AddResponseAsync(searchId, new SupplierResponseRecord(
                    supplier.Code, supplier.Name, SupplierOutcome.NoResponse, null, null, reason, DateTime.UtcNow),
                    CancellationToken.None);
            }

            await _repository.FinishAsync(searchId, status, CancellationToken.None);
            _logger.LogInformation("Search {SearchId} finished with status {Status}", searchId, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save final state of search {SearchId}", searchId);
        }
    }

    private static async Task<bool> WaitForNextAsync(ChannelReader<SupplierResponseRecord> reader, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.WaitToReadAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private static SearchUpdateDto ToUpdate(Guid searchId, int total, int responded, SupplierResponseRecord response) => new()
    {
        Type = response.Outcome == SupplierOutcome.Success ? SearchUpdateType.Price : SearchUpdateType.SupplierFailed,
        SearchId = searchId,
        TotalSuppliers = total,
        Responded = responded,
        SupplierCode = response.SupplierCode,
        SupplierName = response.SupplierName,
        Price = response.Price,
        ResponseTimeMs = response.ResponseTimeMs,
        Error = response.Error,
        Status = SearchStatus.Running
    };
}
