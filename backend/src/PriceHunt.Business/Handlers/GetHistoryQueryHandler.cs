using MediatR;
using PriceHunt.Abstractions.Persistence;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;

namespace PriceHunt.Business.Handlers;

public class GetHistoryQueryHandler : IRequestHandler<GetHistoryQuery, PagedResultDto<HistoryRowDto>>
{
    private readonly IHistoryRepository _history;

    public GetHistoryQueryHandler(IHistoryRepository history)
    {
        _history = history;
    }

    public Task<PagedResultDto<HistoryRowDto>> Handle(GetHistoryQuery request, CancellationToken cancellationToken)
    {
        return _history.GetAsync(request.Filter, cancellationToken);
    }
}
