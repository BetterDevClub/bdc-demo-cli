using BDCDemo.Api.Data;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record UpdateCategoryCommand(Guid Id, string Name, string? Description) : IRequest<bool>;

internal sealed class UpdateCategoryCommandHandler(AppDbContext db) : IRequestHandler<UpdateCategoryCommand, bool>
{
    public async Task<bool> Handle(UpdateCategoryCommand command, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([command.Id], ct);
        if (category is null) return false;
        category.Name = command.Name;
        category.Description = command.Description;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
    }
}
