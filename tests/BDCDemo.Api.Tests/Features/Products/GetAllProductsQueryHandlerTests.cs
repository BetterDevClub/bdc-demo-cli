using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Products.Queries;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Products;

public class GetAllProductsQueryHandlerTests
{
    [Fact]
    public async Task Handle_EmptyDatabase_ShouldReturnEmptyList()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new GetAllProductsQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllProductsQuery(), CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithProducts_ShouldReturnAllProducts()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        db.Products.AddRange(
            new Product { Id = Guid.NewGuid(), Name = "Laptop", Price = 999m, Stock = 5, CreatedAt = DateTime.UtcNow },
            new Product { Id = Guid.NewGuid(), Name = "Phone", Price = 599m, Stock = 10, CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var handler = new GetAllProductsQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllProductsQuery(), CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WithProducts_ShouldReturnOrderedByName()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        db.Products.AddRange(
            new Product { Id = Guid.NewGuid(), Name = "Zebra", Price = 1m, Stock = 1, CreatedAt = DateTime.UtcNow },
            new Product { Id = Guid.NewGuid(), Name = "Alpha", Price = 2m, Stock = 2, CreatedAt = DateTime.UtcNow },
            new Product { Id = Guid.NewGuid(), Name = "Middle", Price = 3m, Stock = 3, CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var handler = new GetAllProductsQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllProductsQuery(), CancellationToken.None);

        // Assert
        result.Select(p => p.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Handle_ProductWithCategory_ShouldIncludeCategoryName()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        db.Products.Add(new Product
        {
            Id = Guid.NewGuid(),
            Name = "Phone",
            Price = 599m,
            Stock = 5,
            CategoryId = category.Id,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var handler = new GetAllProductsQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllProductsQuery(), CancellationToken.None);

        // Assert
        result.Single().CategoryName.Should().Be("Electronics");
    }
}
