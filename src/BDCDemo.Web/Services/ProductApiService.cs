using System.Net.Http.Json;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;

namespace BDCDemo.Web.Services;

public class ProductApiService(HttpClient http)
{
    public virtual async Task<List<ProductResponse>> GetAllProductsAsync(CancellationToken ct = default)
    {
        var response = await http.GetFromJsonAsync<List<ProductResponse>>("/products", ct);
        return response ?? [];
    }

    public virtual async Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default)
        => await http.GetFromJsonAsync<ProductResponse>($"/products/{id}", ct);

    public virtual async Task<Guid> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("/products", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(ct);
    }

    public virtual async Task UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var response = await http.PutAsJsonAsync($"/products/{id}", request, ct);
        response.EnsureSuccessStatusCode();
    }

    public virtual async Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.DeleteAsync($"/products/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
