using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Categories.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Categories;

public class UpdateCategoryCommandHandlerTests
{
    private static Category CreateCategory(string name = "Original") => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = "Original desc",
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task Handle_ExistingCategory_ShouldUpdateAndReturnTrue()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = CreateCategory();
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new UpdateCategoryCommandHandler(db);
        var command = new UpdateCategoryCommand(category.Id, "Updated", "New desc");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var updated = await db.Categories.FindAsync(category.Id);
        updated!.Name.Should().Be("Updated");
        updated.Description.Should().Be("New desc");
    }

    [Fact]
    public async Task Handle_NonExistentCategory_ShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new UpdateCategoryCommandHandler(db);
        var command = new UpdateCategoryCommand(Guid.NewGuid(), "Name", null);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ExistingCategory_ShouldUpdateDescriptionToNull()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = CreateCategory();
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new UpdateCategoryCommandHandler(db);
        var command = new UpdateCategoryCommand(category.Id, "NewName", null);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var updated = await db.Categories.FindAsync(category.Id);
        updated!.Name.Should().Be("NewName");
        updated.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ExistingCategory_ShouldPreserveCreatedAt()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = CreateCategory();
        var originalCreatedAt = category.CreatedAt;
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new UpdateCategoryCommandHandler(db);
        var command = new UpdateCategoryCommand(category.Id, "Updated", null);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await db.Categories.FindAsync(category.Id);
        updated!.CreatedAt.Should().Be(originalCreatedAt);
    }
}
