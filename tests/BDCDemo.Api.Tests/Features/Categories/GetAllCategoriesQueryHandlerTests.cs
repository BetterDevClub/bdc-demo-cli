using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Categories.Queries;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Categories;

public class GetAllCategoriesQueryHandlerTests
{
    [Fact]
    public async Task Handle_EmptyDatabase_ShouldReturnEmptyList()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new GetAllCategoriesQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllCategoriesQuery(), CancellationToken.None);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithCategories_ShouldReturnAllCategories()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        db.Categories.AddRange(
            new Category { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow },
            new Category { Id = Guid.NewGuid(), Name = "Books", CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var handler = new GetAllCategoriesQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllCategoriesQuery(), CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_WithCategories_ShouldReturnOrderedByName()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        db.Categories.AddRange(
            new Category { Id = Guid.NewGuid(), Name = "Zebra", CreatedAt = DateTime.UtcNow },
            new Category { Id = Guid.NewGuid(), Name = "Alpha", CreatedAt = DateTime.UtcNow },
            new Category { Id = Guid.NewGuid(), Name = "Middle", CreatedAt = DateTime.UtcNow }
        );
        await db.SaveChangesAsync();

        var handler = new GetAllCategoriesQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllCategoriesQuery(), CancellationToken.None);

        // Assert
        result.Select(c => c.Name).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task Handle_WithCategories_ShouldMapAllFields()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var id = Guid.NewGuid();
        var date = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        db.Categories.Add(new Category { Id = id, Name = "Test", Description = "Desc", CreatedAt = date });
        await db.SaveChangesAsync();

        var handler = new GetAllCategoriesQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetAllCategoriesQuery(), CancellationToken.None);

        // Assert
        var item = result.Single();
        item.Id.Should().Be(id);
        item.Name.Should().Be("Test");
        item.Description.Should().Be("Desc");
        item.CreatedAt.Should().Be(date);
    }
}
