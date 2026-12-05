using MediatR;
using Microsoft.AspNetCore.Mvc;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Dto.Suppliers;

namespace PriceHunt.Api.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController : ControllerBase
{
    private readonly IMediator _mediator;

    public SuppliersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> Get(CancellationToken cancellationToken)
    {
        return Ok(await _mediator.Send(new GetSuppliersQuery(), cancellationToken));
    }
}
