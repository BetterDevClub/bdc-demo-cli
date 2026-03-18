using BDCDemo.Api.Data.Entities;
using BDCDemo.Api.Features.Categories.Queries;
using BDCDemo.Api.Tests.TestHelpers;
using FluentAssertions;

namespace BDCDemo.Api.Tests.Features.Categories;

public class GetCategoryQueryHandlerTests
{
    [Fact]
    public async Task Handle_ExistingCategory_ShouldReturnCategoryResponse()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = "Electronics",
            Description = "Electronic items",
            CreatedAt = DateTime.UtcNow
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new GetCategoryQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetCategoryQuery(category.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(category.Id);
        result.Name.Should().Be("Electronics");
        result.Description.Should().Be("Electronic items");
    }

    [Fact]
    public async Task Handle_NonExistentCategory_ShouldReturnNull()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var handler = new GetCategoryQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetCategoryQuery(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ExistingCategory_ShouldMapAllFields()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var expectedDate = new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = "Books",
            Description = "Book collection",
            CreatedAt = expectedDate
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var handler = new GetCategoryQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetCategoryQuery(category.Id), CancellationToken.None);

        // Assert
        result!.CreatedAt.Should().Be(expectedDate);
    }

    [Fact]
    public async Task Handle_WhenMultipleCategories_ShouldReturnCorrectOne()
    {
        // Arrange
        await using var db = DbContextFactory.Create();
        var cat1 = new Category { Id = Guid.NewGuid(), Name = "Cat1", CreatedAt = DateTime.UtcNow };
        var cat2 = new Category { Id = Guid.NewGuid(), Name = "Cat2", CreatedAt = DateTime.UtcNow };
        db.Categories.AddRange(cat1, cat2);
        await db.SaveChangesAsync();

        var handler = new GetCategoryQueryHandler(db);

        // Act
        var result = await handler.Handle(new GetCategoryQuery(cat2.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Cat2");
    }
}
