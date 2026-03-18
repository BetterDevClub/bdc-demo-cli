using BDCDemo.Shared.Responses;
using BDCDemo.Web.Pages.Products;
using BDCDemo.Web.Services;
using BDCDemo.Web.Tests.Fakes;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace BDCDemo.Web.Tests.Pages;

public class ProductsListTests : TestContext
{
    [Fact]
    public void ProductsList_WhenProductsExist_RendersRows()
    {
        // Arrange
        var fake = new FakeProductApiService();
        fake.Products =
        [
            new() { Id = Guid.NewGuid(), Name = "Laptop", Price = 999.99m, Stock = 5, CreatedAt = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), Name = "Phone", Price = 599.99m, Stock = 10, CreatedAt = DateTime.UtcNow }
        ];
        Services.AddScoped<ProductApiService>(_ => fake);

        // Act
        var cut = RenderComponent<ProductsList>();

        // Assert
        cut.Markup.Should().Contain("Laptop");
        cut.Markup.Should().Contain("Phone");
    }

    [Fact]
    public void ProductsList_WhenEmpty_RendersNewProductLink()
    {
        // Arrange
        var fake = new FakeProductApiService();
        Services.AddScoped<ProductApiService>(_ => fake);

        // Act
        var cut = RenderComponent<ProductsList>();

        // Assert
        cut.Markup.Should().Contain("New Product");
    }

    [Fact]
    public void ProductsList_WhenLoadFails_RendersError()
    {
        // Arrange
        var fake = new FakeProductApiService { ThrowOnGet = true };
        Services.AddScoped<ProductApiService>(_ => fake);

        // Act
        var cut = RenderComponent<ProductsList>();

        // Assert
        cut.Markup.Should().Contain("Error:");
    }

    [Fact]
    public async Task ProductsList_WhenDeleteClicked_RemovesProduct()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var fake = new FakeProductApiService();
        fake.Products =
        [
            new() { Id = productId, Name = "ToDelete", Price = 1m, Stock = 1, CreatedAt = DateTime.UtcNow }
        ];
        Services.AddScoped<ProductApiService>(_ => fake);

        var cut = RenderComponent<ProductsList>();
        cut.Markup.Should().Contain("ToDelete");

        // Act
        var deleteButton = cut.Find("button");
        await cut.InvokeAsync(() => deleteButton.Click());

        // Assert
        cut.Markup.Should().NotContain("ToDelete");
    }

    [Fact]
    public void ProductsList_WithCategoryName_RendersCategoryName()
    {
        // Arrange
        var fake = new FakeProductApiService();
        fake.Products =
        [
            new() { Id = Guid.NewGuid(), Name = "Phone", Price = 599m, Stock = 5, CategoryName = "Electronics", CreatedAt = DateTime.UtcNow }
        ];
        Services.AddScoped<ProductApiService>(_ => fake);

        // Act
        var cut = RenderComponent<ProductsList>();

        // Assert
        cut.Markup.Should().Contain("Electronics");
    }
}
