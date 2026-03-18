using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Products.Queries;

public record GetAllProductsQuery : IRequest<List<ProductResponse>>;

internal sealed class GetAllProductsQueryHandler(AppDbContext db) : IRequestHandler<GetAllProductsQuery, List<ProductResponse>>
{
    public async Task<List<ProductResponse>> Handle(GetAllProductsQuery query, CancellationToken ct)
    {
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new ProductResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : null,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync(ct);
    }
}
