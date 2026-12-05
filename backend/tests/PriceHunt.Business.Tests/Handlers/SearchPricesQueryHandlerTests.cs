using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Handlers;
using PriceHunt.Business.Options;
using PriceHunt.Business.Tests.Helpers;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Tests.Handlers;

public class SearchPricesQueryHandlerTests
{
    private const string FailureMessage = "Supplier returned an internal error";

    private readonly Mock<ISupplierProvider> _provider = new();
    private readonly Mock<ISearchRepository> _repository = new();
    private readonly Guid _searchId = Guid.NewGuid();
    private readonly List<SupplierResponseRecord> _savedResponses = new();
    private SearchStatus? _finalStatus;

    public SearchPricesQueryHandlerTests()
    {
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<SearchRequestDto>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_searchId);

        _repository
            .Setup(r => r.AddResponseAsync(It.IsAny<Guid>(), It.IsAny<SupplierResponseRecord>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, SupplierResponseRecord, CancellationToken>((_, record, _) => _savedResponses.Add(record))
            .Returns(Task.CompletedTask);

        _repository
            .Setup(r => r.FinishAsync(It.IsAny<Guid>(), It.IsAny<SearchStatus>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, SearchStatus, CancellationToken>((_, status, _) => _finalStatus = status)
            .Returns(Task.CompletedTask);
    }

    private SearchPricesQueryHandler CreateHandler(ISupplier[] suppliers, TimeSpan? maxDuration = null)
    {
        _provider
            .Setup(p => p.Resolve(It.IsAny<IEnumerable<string>?>()))
            .Returns(suppliers);

        return new SearchPricesQueryHandler(
            _provider.Object,
            _repository.Object,
            Microsoft.Extensions.Options.Options.Create(new SearchOptions { MaxDuration = maxDuration ?? TimeSpan.FromSeconds(5) }),
            NullLogger<SearchPricesQueryHandler>.Instance);
    }

    private static Task<decimal> Answer(decimal price) => Task.FromResult(price);

    private static async Task<decimal> NeverAnswer(CancellationToken ct)
    {
        await Task.Delay(Timeout.Infinite, ct);
        return 0m;
    }

    private static async Task<List<SearchUpdateDto>> CollectAsync(
        SearchPricesQueryHandler handler,
        SearchRequestDto request,
        Action<SearchUpdateDto>? onUpdate = null,
        CancellationToken cancellationToken = default)
    {
        var updates = new List<SearchUpdateDto>();
        await foreach (var update in handler.Handle(new SearchPricesQuery(request), cancellationToken))
        {
            updates.Add(update);
            onUpdate?.Invoke(update);
        }
        return updates;
    }

    [Fact]
    public async Task Successful_search_streams_a_price_per_supplier_and_completes()
    {
        var handler = CreateHandler(new[]
        {
            TestData.FakeSupplier("A", _ => Answer(100m)),
            TestData.FakeSupplier("B", _ => Answer(200m))
        });

        var updates = await CollectAsync(handler, TestData.ValidRequest());

        Assert.Equal(
            new[] { SearchUpdateType.Started, SearchUpdateType.Price, SearchUpdateType.Price, SearchUpdateType.Finished },
            updates.Select(u => u.Type));

        var started = updates[0];
        Assert.Equal(_searchId, started.SearchId);
        Assert.Equal(2, started.TotalSuppliers);
        Assert.Equal(SearchStatus.Running, started.Status);

        Assert.Equal(new[] { 100m, 200m }, updates.Where(u => u.Type == SearchUpdateType.Price).Select(u => u.Price!.Value).OrderBy(p => p));

        var finished = updates.Last();
        Assert.Equal(SearchStatus.Completed, finished.Status);
        Assert.Equal(2, finished.Responded);

        Assert.Equal(2, _savedResponses.Count);
        Assert.All(_savedResponses, r => Assert.Equal(SupplierOutcome.Success, r.Outcome));
        Assert.Equal(SearchStatus.Completed, _finalStatus);
    }

    [Fact]
    public async Task Created_search_is_saved_with_the_supplier_codes_that_were_queried()
    {
        var handler = CreateHandler(new[]
        {
            TestData.FakeSupplier("A", _ => Answer(1m)),
            TestData.FakeSupplier("B", _ => Answer(2m))
        });

        await CollectAsync(handler, TestData.ValidRequest());

        _repository.Verify(r => r.CreateAsync(
            It.IsAny<SearchRequestDto>(),
            It.Is<IEnumerable<string>>(codes => codes.SequenceEqual(new[] { "A", "B" })),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Requested_supplier_codes_are_passed_to_the_provider()
    {
        var handler = CreateHandler(new[] { TestData.FakeSupplier("B", _ => Answer(1m)) });

        await CollectAsync(handler, TestData.ValidRequest("B"));

        _provider.Verify(p => p.Resolve(It.Is<IEnumerable<string>?>(codes => codes!.SequenceEqual(new[] { "B" }))), Times.Once);
    }

    [Fact]
    public async Task Failing_supplier_is_reported_and_the_search_still_completes()
    {
        var handler = CreateHandler(new ISupplier[]
        {
            TestData.FakeSupplier("A", _ => Answer(100m)),
            TestData.FakeSupplier("TRANS", _ => Task.FromException<decimal>(new SupplierException("TRANS", FailureMessage)))
        });

        var updates = await CollectAsync(handler, TestData.ValidRequest());

        var failure = Assert.Single(updates, u => u.Type == SearchUpdateType.SupplierFailed);
        Assert.Equal("TRANS", failure.SupplierCode);
        Assert.Equal(FailureMessage, failure.Error);
        Assert.Null(failure.Price);

        var saved = Assert.Single(_savedResponses, r => r.Outcome == SupplierOutcome.Failed);
        Assert.Equal("TRANS", saved.SupplierCode);
        Assert.Equal(FailureMessage, saved.Error);

        // a failed supplier has still answered, so the search is not timed out
        Assert.Equal(SearchStatus.Completed, updates.Last().Status);
        Assert.Equal(SearchStatus.Completed, _finalStatus);
    }

    [Fact]
    public async Task Supplier_that_never_answers_causes_a_timeout()
    {
        var handler = CreateHandler(
            new[]
            {
                TestData.FakeSupplier("A", _ => Answer(100m)),
                TestData.FakeSupplier("NORTH", NeverAnswer)
            },
            maxDuration: TimeSpan.FromMilliseconds(300));

        var updates = await CollectAsync(handler, TestData.ValidRequest());

        var finished = updates.Last();
        Assert.Equal(SearchUpdateType.Finished, finished.Type);
        Assert.Equal(SearchStatus.TimedOut, finished.Status);
        Assert.Equal(1, finished.Responded);

        var noResponse = Assert.Single(_savedResponses, r => r.Outcome == SupplierOutcome.NoResponse);
        Assert.Equal("NORTH", noResponse.SupplierCode);
        Assert.Equal("No response within time limit", noResponse.Error);
        Assert.Null(noResponse.ResponseTimeMs);

        Assert.Equal(SearchStatus.TimedOut, _finalStatus);
    }

    [Fact]
    public async Task Caller_cancelling_the_search_marks_it_cancelled()
    {
        var handler = CreateHandler(new[]
        {
            TestData.FakeSupplier("A", NeverAnswer),
            TestData.FakeSupplier("B", NeverAnswer)
        });
        using var cts = new CancellationTokenSource();

        var updates = await CollectAsync(handler, TestData.ValidRequest(), onUpdate: u =>
        {
            if (u.Type == SearchUpdateType.Started)
                cts.Cancel();
        }, cancellationToken: cts.Token);

        var finished = updates.Last();
        Assert.Equal(SearchUpdateType.Finished, finished.Type);
        Assert.Equal(SearchStatus.Cancelled, finished.Status);

        Assert.All(_savedResponses, r =>
        {
            Assert.Equal(SupplierOutcome.NoResponse, r.Outcome);
            Assert.Equal("Search cancelled", r.Error);
        });
        Assert.Equal(2, _savedResponses.Count);
        Assert.Equal(SearchStatus.Cancelled, _finalStatus);
    }
}
