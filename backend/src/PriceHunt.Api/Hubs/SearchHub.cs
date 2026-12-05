using MediatR;
using Microsoft.AspNetCore.SignalR;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Abstractions.Validation;
using PriceHunt.Dto.Search;

namespace PriceHunt.Api.Hubs;

public class SearchHub : Hub
{
    private readonly IMediator _mediator;
    private readonly ISearchRequestValidator _validator;

    public SearchHub(IMediator mediator, ISearchRequestValidator validator)
    {
        _mediator = mediator;
        _validator = validator;
    }

    // The client cancels the stream (or disconnects) -> SignalR cancels the token -> suppliers are cancelled.
    public IAsyncEnumerable<SearchUpdateDto> Search(SearchRequestDto request, CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request);
        if (errors.Count > 0)
            throw new HubException(string.Join(" ", errors));

        return _mediator.CreateStream(new SearchPricesQuery(request), cancellationToken);
    }
}
