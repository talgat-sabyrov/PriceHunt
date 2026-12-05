using Moq;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Tests.Helpers;

internal static class TestData
{
    public static SearchRequestDto ValidRequest(params string[] suppliers) => new()
    {
        FromLocation = "Shanghai",
        ToLocation = "Rotterdam",
        FromDate = new DateOnly(2027, 1, 10),
        ToDate = new DateOnly(2027, 1, 20),
        Suppliers = suppliers.ToList()
    };

    /// <summary>A supplier whose GetPriceAsync behaves as given.</summary>
    public static ISupplier FakeSupplier(string code, Func<CancellationToken, Task<decimal>> behavior)
    {
        var supplier = new Mock<ISupplier>();
        supplier.SetupGet(s => s.Code).Returns(code);
        supplier.SetupGet(s => s.Name).Returns($"{code} Name");
        supplier.Setup(s => s.GetPriceAsync(It.IsAny<SearchRequestDto>(), It.IsAny<CancellationToken>()))
            .Returns<SearchRequestDto, CancellationToken>((_, ct) => behavior(ct));
        return supplier.Object;
    }

    public static ISupplier FakeSupplier(string code) => FakeSupplier(code, _ => Task.FromResult(100m));
}
