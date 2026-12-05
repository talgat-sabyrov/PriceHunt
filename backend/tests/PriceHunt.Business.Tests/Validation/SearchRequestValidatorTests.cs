using Moq;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Business.Tests.Helpers;
using PriceHunt.Business.Validation;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Tests.Validation;

public class SearchRequestValidatorTests
{
    private static SearchRequestValidator CreateValidator(params string[] knownCodes)
    {
        var provider = new Mock<ISupplierProvider>();
        provider.Setup(p => p.GetAll()).Returns(knownCodes.Select(c => TestData.FakeSupplier(c)).ToList());
        return new SearchRequestValidator(provider.Object);
    }

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var errors = CreateValidator("A", "B").Validate(TestData.ValidRequest("A"));

        Assert.Empty(errors);
    }

    [Fact]
    public void Same_from_and_to_date_is_allowed()
    {
        var request = TestData.ValidRequest();
        request.ToDate = request.FromDate;

        Assert.Empty(CreateValidator().Validate(request));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_from_location_is_rejected(string value)
    {
        var request = TestData.ValidRequest();
        request.FromLocation = value;

        var errors = CreateValidator().Validate(request);

        Assert.Single(errors);
        Assert.Equal("From location is required.", errors[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_to_location_is_rejected(string value)
    {
        var request = TestData.ValidRequest();
        request.ToLocation = value;

        var errors = CreateValidator().Validate(request);

        Assert.Single(errors);
        Assert.Equal("To location is required.", errors[0]);
    }

    [Fact]
    public void Location_longer_than_100_characters_is_rejected()
    {
        var request = TestData.ValidRequest();
        request.FromLocation = new string('x', 101);
        request.ToLocation = new string('y', 101);

        var errors = CreateValidator().Validate(request);

        Assert.Equal(2, errors.Count);
        Assert.Contains("From location must be 100 characters or less.", errors);
        Assert.Contains("To location must be 100 characters or less.", errors);
    }

    [Fact]
    public void Location_of_exactly_100_characters_is_accepted()
    {
        var request = TestData.ValidRequest();
        request.FromLocation = new string('x', 100);

        Assert.Empty(CreateValidator().Validate(request));
    }

    [Fact]
    public void Default_dates_are_rejected()
    {
        var request = TestData.ValidRequest();
        request.FromDate = default;
        request.ToDate = default;

        var errors = CreateValidator().Validate(request);

        Assert.Single(errors);
        Assert.Equal("Both dates are required.", errors[0]);
    }

    [Fact]
    public void To_date_before_from_date_is_rejected()
    {
        var request = TestData.ValidRequest();
        request.ToDate = request.FromDate.AddDays(-1);

        var errors = CreateValidator().Validate(request);

        Assert.Single(errors);
        Assert.Equal("To date can't be earlier than from date.", errors[0]);
    }

    [Fact]
    public void Unknown_supplier_codes_are_listed()
    {
        var errors = CreateValidator("A").Validate(TestData.ValidRequest("A", "AAA", "BBB"));

        Assert.Single(errors);
        Assert.Equal("Unknown suppliers: AAA, BBB", errors[0]);
    }

    [Fact]
    public void Supplier_codes_match_case_insensitively()
    {
        var errors = CreateValidator("SWIFT").Validate(TestData.ValidRequest("swift"));

        Assert.Empty(errors);
    }

    [Fact]
    public void Empty_supplier_list_means_all_suppliers_and_is_valid()
    {
        var errors = CreateValidator("A").Validate(TestData.ValidRequest());

        Assert.Empty(errors);
    }

    [Fact]
    public void Multiple_problems_are_all_reported()
    {
        var request = new SearchRequestDto
        {
            FromLocation = "",
            ToLocation = "",
            FromDate = default,
            ToDate = default,
            Suppliers = new List<string> { "NOPE" }
        };

        var errors = CreateValidator("A").Validate(request);

        Assert.Equal(4, errors.Count);
    }
}
