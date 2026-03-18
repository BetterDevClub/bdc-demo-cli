using BDCDemo.Api.Data;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record DeleteCategoryCommand(Guid Id) : IRequest<bool>;

internal sealed class DeleteCategoryCommandHandler(AppDbContext db) : IRequestHandler<DeleteCategoryCommand, bool>
{
    public async Task<bool> Handle(DeleteCategoryCommand command, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([command.Id], ct);
        if (category is null) return false;
        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
