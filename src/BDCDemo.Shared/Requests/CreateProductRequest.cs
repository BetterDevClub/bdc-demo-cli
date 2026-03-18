namespace BDCDemo.Shared.Requests;

public record CreateProductRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public Guid? CategoryId { get; init; }
}
