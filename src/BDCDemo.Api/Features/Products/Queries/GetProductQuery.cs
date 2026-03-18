using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Products.Queries;

public record GetProductQuery(Guid Id) : IRequest<ProductResponse?>;

internal sealed class GetProductQueryHandler(AppDbContext db) : IRequestHandler<GetProductQuery, ProductResponse?>
{
    public async Task<ProductResponse?> Handle(GetProductQuery query, CancellationToken ct)
    {
        return await db.Products
            .AsNoTracking()
            .Where(p => p.Id == query.Id)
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
            .FirstOrDefaultAsync(ct);
    }
}
