using BDCDemo.Api.Data;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record DeleteProductCommand(Guid Id) : IRequest<bool>;

internal sealed class DeleteProductCommandHandler(AppDbContext db) : IRequestHandler<DeleteProductCommand, bool>
{
    public async Task<bool> Handle(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([command.Id], ct);
        if (product is null) return false;
        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
