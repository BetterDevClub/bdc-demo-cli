using BDCDemo.Api.Data;
using BDCDemo.Api.Data.Entities;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record CreateProductCommand(string Name, string? Description, decimal Price, int Stock, Guid? CategoryId) : IRequest<Guid>;

internal sealed class CreateProductCommandHandler(AppDbContext db) : IRequestHandler<CreateProductCommand, Guid>
{
    public async Task<Guid> Handle(CreateProductCommand command, CancellationToken ct)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            Description = command.Description,
            Price = command.Price,
            Stock = command.Stock,
            CategoryId = command.CategoryId,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return product.Id;
    }
}

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Stock).GreaterThanOrEqualTo(0);
    }
}
