using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Categories.Queries;

public record GetAllCategoriesQuery : IRequest<List<CategoryResponse>>;

internal sealed class GetAllCategoriesQueryHandler(AppDbContext db) : IRequestHandler<GetAllCategoriesQuery, List<CategoryResponse>>
{
    public async Task<List<CategoryResponse>> Handle(GetAllCategoriesQuery query, CancellationToken ct)
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);
    }
}
