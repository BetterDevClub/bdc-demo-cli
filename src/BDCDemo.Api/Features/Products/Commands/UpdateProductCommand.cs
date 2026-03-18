using BDCDemo.Api.Data;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record UpdateProductCommand(Guid Id, string Name, string? Description, decimal Price, int Stock, Guid? CategoryId) : IRequest<bool>;

internal sealed class UpdateProductCommandHandler(AppDbContext db) : IRequestHandler<UpdateProductCommand, bool>
{
    public async Task<bool> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([command.Id], ct);
        if (product is null) return false;
        product.Name = command.Name;
        product.Description = command.Description;
        product.Price = command.Price;
        product.Stock = command.Stock;
        product.CategoryId = command.CategoryId;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Stock).GreaterThanOrEqualTo(0);
    }
}
