using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Products.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Products;

public class UpdateProductCommandHandlerTests
{
    private static Product CreateProduct() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Original",
        Description = "Original desc",
        Price = 10m,
        Stock = 5,
        CreatedAt = DateTime.UtcNow
    };

    [Fact]
    public async Task Handle_ExistingProduct_ShouldUpdateAndReturnTrue()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = CreateProduct();
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new UpdateProductCommandHandler(db);
        var command = new UpdateProductCommand(product.Id, "Updated", "New desc", 20m, 10, null);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var updated = await db.Products.FindAsync(product.Id);
        updated!.Name.Should().Be("Updated");
        updated.Price.Should().Be(20m);
        updated.Stock.Should().Be(10);
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new UpdateProductCommandHandler(db);

        // Act
        var result = await handler.Handle(new UpdateProductCommand(Guid.NewGuid(), "Name", null, 1m, 1, null), CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_ExistingProduct_ShouldUpdateCategoryId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = CreateProduct();
        db.Products.Add(product);
        var category = new Category { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new UpdateProductCommandHandler(db);
        var command = new UpdateProductCommand(product.Id, "Name", null, 1m, 1, category.Id);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await db.Products.FindAsync(product.Id);
        updated!.CategoryId.Should().Be(category.Id);
    }

    [Fact]
    public async Task Handle_ExistingProduct_ShouldClearCategoryId()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = CreateProduct();
        product.CategoryId = Guid.NewGuid();
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new UpdateProductCommandHandler(db);
        var command = new UpdateProductCommand(product.Id, "Name", null, 1m, 1, null);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        var updated = await db.Products.FindAsync(product.Id);
        updated!.CategoryId.Should().BeNull();
    }
}
