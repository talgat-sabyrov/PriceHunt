using MediatR;
using PriceHunt.Abstractions.Queries;
using PriceHunt.Abstractions.Suppliers;
using PriceHunt.Dto.Suppliers;

namespace PriceHunt.Business.Handlers;

public class GetSuppliersQueryHandler : IRequestHandler<GetSuppliersQuery, IReadOnlyList<SupplierDto>>
{
    private readonly ISupplierProvider _suppliers;

    public GetSuppliersQueryHandler(ISupplierProvider suppliers)
    {
        _suppliers = suppliers;
    }

    public Task<IReadOnlyList<SupplierDto>> Handle(GetSuppliersQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<SupplierDto> result = _suppliers.GetAll()
            .Select(s => new SupplierDto(s.Code, s.Name))
            .ToList();

        return Task.FromResult(result);
    }
}
