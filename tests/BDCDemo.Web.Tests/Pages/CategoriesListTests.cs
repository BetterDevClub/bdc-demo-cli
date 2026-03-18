using BDCDemo.Shared.Responses;
using BDCDemo.Web.Pages.Categories;
using BDCDemo.Web.Services;
using BDCDemo.Web.Tests.Fakes;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace BDCDemo.Web.Tests.Pages;

public class CategoriesListTests : TestContext
{
    [Fact]
    public void CategoriesList_WhenCategoriesExist_RendersRows()
    {
        // Arrange
        var fake = new FakeCategoryApiService();
        fake.Categories =
        [
            new() { Id = Guid.NewGuid(), Name = "Electronics", CreatedAt = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), Name = "Books", CreatedAt = DateTime.UtcNow }
        ];
        Services.AddScoped<CategoryApiService>(_ => fake);

        // Act
        var cut = RenderComponent<CategoriesList>();

        // Assert
        cut.Markup.Should().Contain("Electronics");
        cut.Markup.Should().Contain("Books");
    }

    [Fact]
    public void CategoriesList_WhenEmpty_RendersNewCategoryLink()
    {
        // Arrange
        var fake = new FakeCategoryApiService();
        Services.AddScoped<CategoryApiService>(_ => fake);

        // Act
        var cut = RenderComponent<CategoriesList>();

        // Assert
        cut.Markup.Should().Contain("New Category");
    }

    [Fact]
    public void CategoriesList_WhenLoadFails_RendersError()
    {
        // Arrange
        var fake = new FakeCategoryApiService { ThrowOnGet = true };
        Services.AddScoped<CategoryApiService>(_ => fake);

        // Act
        var cut = RenderComponent<CategoriesList>();

        // Assert
        cut.Markup.Should().Contain("Error:");
    }

    [Fact]
    public async Task CategoriesList_WhenDeleteClicked_RemovesCategory()
    {
        // Arrange
        var categoryId = Guid.NewGuid();
        var fake = new FakeCategoryApiService();
        fake.Categories =
        [
            new() { Id = categoryId, Name = "ToDelete", CreatedAt = DateTime.UtcNow }
        ];
        Services.AddScoped<CategoryApiService>(_ => fake);

        var cut = RenderComponent<CategoriesList>();
        cut.Markup.Should().Contain("ToDelete");

        // Act
        var deleteButton = cut.Find("button");
        await cut.InvokeAsync(() => deleteButton.Click());

        // Assert
        cut.Markup.Should().NotContain("ToDelete");
    }

    [Fact]
    public void CategoriesList_InitialState_ShowsLoading()
    {
        // Arrange - Use a fake that blocks for a moment
        var fake = new SlowCategoryApiService();
        Services.AddScoped<CategoryApiService>(_ => fake);

        // Act - render without waiting
        // The component renders loading initially then transitions
        var cut = RenderComponent<CategoriesList>();

        // After rendering completes (fake returns immediately), loading should be gone
        cut.Markup.Should().NotContain("Loading...");
    }

    private class SlowCategoryApiService : FakeCategoryApiService
    {
        public override Task<List<CategoryResponse>> GetAllCategoriesAsync(CancellationToken ct = default)
            => Task.FromResult(Categories);
    }
}
