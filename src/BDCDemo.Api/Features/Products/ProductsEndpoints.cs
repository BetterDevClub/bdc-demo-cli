using BDCDemo.Api.Features.Products.Commands;
using BDCDemo.Api.Features.Products.Queries;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BDCDemo.Api.Features.Products;

public static class ProductsEndpoints
{
    public static IEndpointRouteBuilder MapProductsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/products").WithTags("Products");

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetAllProductsQuery(), ct)))
            .WithName("GetAllProducts")
            .Produces<List<ProductResponse>>();

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetProductQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetProduct")
        .Produces<ProductResponse>()
        .Produces(404);

        group.MapPost("/", async (CreateProductRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new CreateProductCommand(request.Name, request.Description, request.Price, request.Stock, request.CategoryId), ct);
            return Results.CreatedAtRoute("GetProduct", new { id }, id);
        })
        .WithName("CreateProduct")
        .Produces<Guid>(201)
        .Produces<ValidationProblemDetails>(400);

        group.MapPut("/{id:guid}", async (Guid id, UpdateProductRequest request, ISender sender, CancellationToken ct) =>
        {
            var updated = await sender.Send(new UpdateProductCommand(id, request.Name, request.Description, request.Price, request.Stock, request.CategoryId), ct);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateProduct")
        .Produces(204)
        .Produces(404);

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var deleted = await sender.Send(new DeleteProductCommand(id), ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteProduct")
        .Produces(204)
        .Produces(404);

        return app;
    }
}
