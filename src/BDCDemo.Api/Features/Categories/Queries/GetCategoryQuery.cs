using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Categories.Queries;

public record GetCategoryQuery(Guid Id) : IRequest<CategoryResponse?>;

internal sealed class GetCategoryQueryHandler(AppDbContext db) : IRequestHandler<GetCategoryQuery, CategoryResponse?>
{
    public async Task<CategoryResponse?> Handle(GetCategoryQuery query, CancellationToken ct)
    {
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == query.Id)
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }
}
