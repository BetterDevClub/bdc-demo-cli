using System.Net.Http.Json;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;

namespace BDCDemo.Web.Services;

public class CategoryApiService(HttpClient http)
{
    public virtual async Task<List<CategoryResponse>> GetAllCategoriesAsync(CancellationToken ct = default)
    {
        var response = await http.GetFromJsonAsync<List<CategoryResponse>>("/categories", ct);
        return response ?? [];
    }

    public virtual async Task<CategoryResponse?> GetCategoryAsync(Guid id, CancellationToken ct = default)
        => await http.GetFromJsonAsync<CategoryResponse>($"/categories/{id}", ct);

    public virtual async Task<Guid> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("/categories", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(ct);
    }

    public virtual async Task UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var response = await http.PutAsJsonAsync($"/categories/{id}", request, ct);
        response.EnsureSuccessStatusCode();
    }

    public virtual async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        var response = await http.DeleteAsync($"/categories/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
