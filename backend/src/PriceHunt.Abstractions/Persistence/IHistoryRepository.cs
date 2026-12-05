using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;

namespace PriceHunt.Abstractions.Persistence;

public interface IHistoryRepository
{
    Task<PagedResultDto<HistoryRowDto>> GetAsync(HistoryFilterDto filter, CancellationToken cancellationToken);
}
