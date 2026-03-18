using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using BDCDemo.Web.Services;

namespace BDCDemo.Web.Tests.Fakes;

public class FakeCategoryApiService : CategoryApiService
{
    public FakeCategoryApiService() : base(null!) { }

    public List<CategoryResponse> Categories { get; set; } = [];
    public bool ThrowOnGet { get; set; }
    public bool ThrowOnDelete { get; set; }
    public Guid CreatedId { get; set; } = Guid.NewGuid();

    public override Task<List<CategoryResponse>> GetAllCategoriesAsync(CancellationToken ct = default)
    {
        if (ThrowOnGet) throw new HttpRequestException("Network error");
        return Task.FromResult(Categories);
    }

    public override Task<CategoryResponse?> GetCategoryAsync(Guid id, CancellationToken ct = default)
    {
        if (ThrowOnGet) throw new HttpRequestException("Network error");
        return Task.FromResult(Categories.FirstOrDefault(c => c.Id == id));
    }

    public override Task<Guid> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
        => Task.FromResult(CreatedId);

    public override Task UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default)
        => Task.CompletedTask;

    public override Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        if (ThrowOnDelete) throw new HttpRequestException("Network error");
        Categories = Categories.Where(c => c.Id != id).ToList();
        return Task.CompletedTask;
    }
}
