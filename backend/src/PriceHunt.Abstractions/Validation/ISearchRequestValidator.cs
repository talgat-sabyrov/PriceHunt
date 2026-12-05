using PriceHunt.Dto.Search;

namespace PriceHunt.Abstractions.Validation;

public interface ISearchRequestValidator
{
    IReadOnlyList<string> Validate(SearchRequestDto request);
}
