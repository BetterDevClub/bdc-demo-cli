using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using BDCDemo.Web.Services;

namespace BDCDemo.Web.Tests.Fakes;

public class FakeProductApiService : ProductApiService
{
    public FakeProductApiService() : base(null!) { }

    public List<ProductResponse> Products { get; set; } = [];
    public bool ThrowOnGet { get; set; }
    public Guid CreatedId { get; set; } = Guid.NewGuid();

    public override Task<List<ProductResponse>> GetAllProductsAsync(CancellationToken ct = default)
    {
        if (ThrowOnGet) throw new HttpRequestException("Network error");
        return Task.FromResult(Products);
    }

    public override Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default)
    {
        if (ThrowOnGet) throw new HttpRequestException("Network error");
        return Task.FromResult(Products.FirstOrDefault(p => p.Id == id));
    }

    public override Task<Guid> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
        => Task.FromResult(CreatedId);

    public override Task UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
        => Task.CompletedTask;

    public override Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        Products = Products.Where(p => p.Id != id).ToList();
        return Task.CompletedTask;
    }
}
