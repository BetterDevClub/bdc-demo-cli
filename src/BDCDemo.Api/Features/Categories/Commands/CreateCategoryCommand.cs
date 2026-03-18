using BDCDemo.Api.Data;
using BDCDemo.Api.Data.Entities;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record CreateCategoryCommand(string Name, string? Description) : IRequest<Guid>;

internal sealed class CreateCategoryCommandHandler(AppDbContext db) : IRequestHandler<CreateCategoryCommand, Guid>
{
    public async Task<Guid> Handle(CreateCategoryCommand command, CancellationToken ct)
    {
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            Description = command.Description,
            CreatedAt = DateTime.UtcNow
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return category.Id;
    }
}

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
    }
}
