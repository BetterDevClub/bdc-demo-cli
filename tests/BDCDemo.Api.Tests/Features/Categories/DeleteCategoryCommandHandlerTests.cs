using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Categories.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Categories;

public class DeleteCategoryCommandHandlerTests
{
    [Fact]
    public async Task Handle_ExistingCategory_ShouldDeleteAndReturnTrue()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category { Id = Guid.NewGuid(), Name = "ToDelete", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new DeleteCategoryCommandHandler(db);

        // Act
        var result = await handler.Handle(new DeleteCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var deleted = await db.Categories.FindAsync(category.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task Handle_NonExistentCategory_ShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new DeleteCategoryCommandHandler(db);

        // Act
        var result = await handler.Handle(new DeleteCategoryCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_DeleteCategory_ShouldNotAffectOtherCategories()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var cat1 = new Category { Id = Guid.NewGuid(), Name = "Cat1", CreatedAt = DateTime.UtcNow };
        var cat2 = new Category { Id = Guid.NewGuid(), Name = "Cat2", CreatedAt = DateTime.UtcNow };
        db.Categories.AddRange(cat1, cat2);
        await db.SaveChangesAsync();

        var handler = new DeleteCategoryCommandHandler(db);

        // Act
        await handler.Handle(new DeleteCategoryCommand(cat1.Id), CancellationToken.None);

        // Assert
        db.Categories.Count().Should().Be(1);
        var remaining = await db.Categories.FindAsync(cat2.Id);
        remaining.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_DeleteSameIdTwice_SecondShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category { Id = Guid.NewGuid(), Name = "ToDelete", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new DeleteCategoryCommandHandler(db);

        // Act
        var first = await handler.Handle(new DeleteCategoryCommand(category.Id), CancellationToken.None);
        var second = await handler.Handle(new DeleteCategoryCommand(category.Id), CancellationToken.None);

        // Assert
        first.Should().BeTrue();
        second.Should().BeFalse();
    }
}
