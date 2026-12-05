using MediatR;
using Microsoft.AspNetCore.Mvc;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Dto.Common;
using PriceHunt.Dto.History;

namespace PriceHunt.Api.Controllers;

[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private readonly IMediator _mediator;

    public HistoryController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<HistoryRowDto>>> Get([FromQuery] HistoryFilterDto filter, CancellationToken cancellationToken)
    {
        if (filter.StartDate.HasValue && filter.EndDate.HasValue && filter.EndDate < filter.StartDate)
            return BadRequest("End date can't be earlier than start date.");

        return Ok(await _mediator.Send(new GetHistoryQuery(filter), cancellationToken));
    }
}
