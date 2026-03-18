using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Products.Queries;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Products;

public class GetProductQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExistingProduct_ShouldReturnProductResponse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = "Laptop",
            Description = "A laptop",
            Price = 999.99m,
            Stock = 10,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new GetProductQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetProductQuery(product.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(product.Id);
        result.Name.Should().Be("Laptop");
        result.Price.Should().Be(999.99m);
        result.Stock.Should().Be(10);
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ShouldReturnNull()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new GetProductQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetProductQuery(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ProductWithCategory_ShouldIncludeCategoryName()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow };
        db.Categories.Add(category);
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = "Phone",
            Price = 599m,
            Stock = 5,
            CategoryId = category.Id,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new GetProductQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetProductQuery(product.Id), CancellationToken.None);

        // Assert
        result!.CategoryId.Should().Be(category.Id);
        result.CategoryName.Should().Be("Electronics");
    }

    [Fact]
    public async Task Handle_ProductWithoutCategory_ShouldReturnNullCategoryName()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var product = new Product { Id = Guid.NewGuid(), Name = "Widget", Price = 9.99m, Stock = 100, CreatedAt = DateTime.UtcNow };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var handler = new GetProductQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetProductQuery(product.Id), CancellationToken.None);

        // Assert
        result!.CategoryId.Should().BeNull();
        result.CategoryName.Should().BeNull();
    }
}
