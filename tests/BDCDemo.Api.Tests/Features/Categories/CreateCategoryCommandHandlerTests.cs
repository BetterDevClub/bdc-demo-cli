using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Categories.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Categories;

public class CreateCategoryCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateCategoryAndReturnId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateCategoryCommandHandler(db);
        var command = new CreateCategoryCommand("Electronics", "Electronic items");

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        id.Should().NotBeEmpty();
        var saved = await db.Categories.FindAsync(id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("Electronics");
        saved.Description.Should().Be("Electronic items");
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldPersistCreatedAt()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateCategoryCommandHandler(db);
        var before = DateTime.UtcNow;
        var command = new CreateCategoryCommand("Books", null);

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        var saved = await db.Categories.FindAsync(id);
        saved!.CreatedAt.Should().BeOnOrAfter(before);
        saved.CreatedAt.Should().BeOnOrBefore(DateTime.UtcNow);
    }

    [Fact]
    public async Task Handle_CategoryWithNoDescription_ShouldAllowNullDescription()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateCategoryCommandHandler(db);
        var command = new CreateCategoryCommand("Sports", null);

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        var saved = await db.Categories.FindAsync(id);
        saved.Should().NotBeNull();
        saved!.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_MultipleCategories_EachGetUniqueId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateCategoryCommandHandler(db);

        // Act
        var id1 = await handler.Handle(new CreateCategoryCommand("Cat1", null), CancellationToken.None);
        var id2 = await handler.Handle(new CreateCategoryCommand("Cat2", null), CancellationToken.None);

        // Assert
        id1.Should().NotBe(id2);
        db.Categories.Count().Should().Be(2);
    }
}
