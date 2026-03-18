using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Products.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Products;

public class CreateProductCommandHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateProductAndReturnId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateProductCommandHandler(db);
        var command = new CreateProductCommand("Laptop", "A laptop", 999.99m, 10, null);

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        id.Should().NotBeEmpty();
        var saved = await db.Products.FindAsync(id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("Laptop");
        saved.Price.Should().Be(999.99m);
        saved.Stock.Should().Be(10);
    }

    [Fact]
    public async Task Handle_WithCategoryId_ShouldAssignCategory()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new CreateProductCommandHandler(db);
        var command = new CreateProductCommand("Phone", null, 599.99m, 5, category.Id);

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        var saved = await db.Products.FindAsync(id);
        saved!.CategoryId.Should().Be(category.Id);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldPersistCreatedAt()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateProductCommandHandler(db);
        var before = DateTime.UtcNow;
        var command = new CreateProductCommand("Widget", null, 9.99m, 100, null);

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        var saved = await db.Products.FindAsync(id);
        saved!.CreatedAt.Should().BeOnOrAfter(before);
    }

    [Fact]
    public async Task Handle_MultipleProducts_EachGetUniqueId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new CreateProductCommandHandler(db);

        // Act
        var id1 = await handler.Handle(new CreateProductCommand("P1", null, 1m, 1, null), CancellationToken.None);
        var id2 = await handler.Handle(new CreateProductCommand("P2", null, 2m, 2, null), CancellationToken.None);

        // Assert
        id1.Should().NotBe(id2);
        db.Products.Count().Should().Be(2);
    }
}
