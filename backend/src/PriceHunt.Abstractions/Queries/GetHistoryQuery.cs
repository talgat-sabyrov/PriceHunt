using MediatR;
using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;

namespace PriceHunt.Abstractions.Queries;

public record GetHistoryQuery(HistoryFilterDto Filter) : IRequest<PagedResultDto<HistoryRowDto>>;
