using MediatR;
using PriceHunt.Dto.Suppliers;

namespace PriceHunt.Abstractions.Queries;

public record GetSuppliersQuery : IRequest<IReadOnlyList<SupplierDto>>;
