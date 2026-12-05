using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Abstractions.Validation;
using PriceHunt.Dto.Search;

namespace PriceHunt.Business.Validation;

public class SearchRequestValidator : ISearchRequestValidator
{
    private const int MaxLocationLength = 100;

    private readonly ISupplierProvider _suppliers;

    public SearchRequestValidator(ISupplierProvider suppliers)
    {
        _suppliers = suppliers;
    }

    public IReadOnlyList<string> Validate(SearchRequestDto request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.FromLocation))
            errors.Add("From location is required.");
        else if (request.FromLocation.Length > MaxLocationLength)
            errors.Add($"From location must be {MaxLocationLength} characters or less.");

        if (string.IsNullOrWhiteSpace(request.ToLocation))
            errors.Add("To location is required.");
        else if (request.ToLocation.Length > MaxLocationLength)
            errors.Add($"To location must be {MaxLocationLength} characters or less.");

        if (request.FromDate == default || request.ToDate == default)
            errors.Add("Both dates are required.");
        else if (request.ToDate < request.FromDate)
            errors.Add("To date can't be earlier than from date.");

        if (request.Suppliers.Count > 0)
        {
            var known = _suppliers.GetAll().Select(s => s.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var unknown = request.Suppliers.Where(c => !known.Contains(c)).ToList();
            if (unknown.Count > 0)
                errors.Add($"Unknown suppliers: {string.Join(", ", unknown)}");
        }

        return errors;
    }
}
