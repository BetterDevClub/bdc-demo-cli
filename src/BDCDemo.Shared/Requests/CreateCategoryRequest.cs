namespace BDCDemo.Shared.Requests;

public record CreateCategoryRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
