using BDCDemo.Api.Features.Categories.Commands;
using BDCDemo.Api.Features.Categories.Queries;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BDCDemo.Api.Features.Categories;

public static class CategoriesEndpoints
{
    public static IEndpointRouteBuilder MapCategoriesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/categories").WithTags("Categories");

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new GetAllCategoriesQuery(), ct)))
            .WithName("GetAllCategories")
            .Produces<List<CategoryResponse>>();

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetCategoryQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("GetCategory")
        .Produces<CategoryResponse>()
        .Produces(404);

        group.MapPost("/", async (CreateCategoryRequest request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new CreateCategoryCommand(request.Name, request.Description), ct);
            return Results.CreatedAtRoute("GetCategory", new { id }, id);
        })
        .WithName("CreateCategory")
        .Produces<Guid>(201)
        .Produces<ValidationProblemDetails>(400);

        group.MapPut("/{id:guid}", async (Guid id, UpdateCategoryRequest request, ISender sender, CancellationToken ct) =>
        {
            var updated = await sender.Send(new UpdateCategoryCommand(id, request.Name, request.Description), ct);
            return updated ? Results.NoContent() : Results.NotFound();
        })
        .WithName("UpdateCategory")
        .Produces(204)
        .Produces(404);

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var deleted = await sender.Send(new DeleteCategoryCommand(id), ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteCategory")
        .Produces(204)
        .Produces(404);

        return app;
    }
}
