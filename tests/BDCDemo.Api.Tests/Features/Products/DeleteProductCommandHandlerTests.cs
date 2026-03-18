using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Products.Commands;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Products;

public class DeleteProductCommandHandlerTests
{
    [Fact]
    public async Task Handle_ExistingProduct_ShouldDeleteAndReturnTrue()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = new Product { Id = Guid.NewGuid(), Name = "ToDelete", Price = 1m, Stock = 1, CreatedAt = DateTime.UtcNow };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new DeleteProductCommandHandler(db);

        // Act
        var result = await handler.Handle(new DeleteProductCommand(product.Id), CancellationToken.None);

        // Assert
        result.Should().BeTrue();
        var deleted = await db.Products.FindAsync(product.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new DeleteProductCommandHandler(db);

        // Act
        var result = await handler.Handle(new DeleteProductCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_DeleteProduct_ShouldNotAffectOtherProducts()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var p1 = new Product { Id = Guid.NewGuid(), Name = "P1", Price = 1m, Stock = 1, CreatedAt = DateTime.UtcNow };
        var p2 = new Product { Id = Guid.NewGuid(), Name = "P2", Price = 2m, Stock = 2, CreatedAt = DateTime.UtcNow };
        db.Products.AddRange(p1, p2);
        await db.SaveChangesAsync();

        var handler = new DeleteProductCommandHandler(db);

        // Act
        await handler.Handle(new DeleteProductCommand(p1.Id), CancellationToken.None);

        // Assert
        db.Products.Count().Should().Be(1);
        var remaining = await db.Products.FindAsync(p2.Id);
        remaining.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_DeleteSameIdTwice_SecondShouldReturnFalse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = new Product { Id = Guid.NewGuid(), Name = "ToDelete", Price = 1m, Stock = 1, CreatedAt = DateTime.UtcNow };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new DeleteProductCommandHandler(db);

        // Act
        var first = await handler.Handle(new DeleteProductCommand(product.Id), CancellationToken.None);
        var second = await handler.Handle(new DeleteProductCommand(product.Id), CancellationToken.None);

        // Assert
        first.Should().BeTrue();
        second.Should().BeFalse();
    }
}
