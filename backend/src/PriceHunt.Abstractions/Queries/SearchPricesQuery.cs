using MediatR;
using PriceHunt.Dto.Search;

namespace PriceHunt.Abstractions.Queries;

public record SearchPricesQuery(SearchRequestDto Request) : IStreamRequest<SearchUpdateDto>;
