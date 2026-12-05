using Moq;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Handlers;
using PriceHunt.Business.Tests.Helpers;
using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;
using PriceHunt.Dto.Suppliers;

namespace PriceHunt.Business.Tests.Handlers;

public class GetSuppliersQueryHandlerTests
{
    [Fact]
    public async Task Maps_every_supplier_to_a_dto()
    {
        var provider = new Mock<ISupplierProvider>();
        provider.Setup(p => p.GetAll()).Returns(new List<ISupplier>
        {
            TestData.FakeSupplier("SWIFT"),
            TestData.FakeSupplier("BLUE")
        });
        var handler = new GetSuppliersQueryHandler(provider.Object);

        var result = await handler.Handle(new GetSuppliersQuery(), CancellationToken.None);

        Assert.Equal(new[] { new SupplierDto("SWIFT", "SWIFT Name"), new SupplierDto("BLUE", "BLUE Name") }, result);
    }
}

public class GetHistoryQueryHandlerTests
{
    [Fact]
    public async Task Passes_the_filter_to_the_repository_and_returns_its_page()
    {
        var filter = new HistoryFilterDto { Page = 2, PageSize = 10, IncludeFailed = true };
        var page = new PagedResultDto<HistoryRowDto> { TotalCount = 42, Page = 2, PageSize = 10 };
        var repository = new Mock<IHistoryRepository>();
        repository.Setup(r => r.GetAsync(filter, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        var handler = new GetHistoryQueryHandler(repository.Object);

        var result = await handler.Handle(new GetHistoryQuery(filter), CancellationToken.None);

        Assert.Same(page, result);
        repository.Verify(r => r.GetAsync(filter, It.IsAny<CancellationToken>()), Times.Once);
    }
}
