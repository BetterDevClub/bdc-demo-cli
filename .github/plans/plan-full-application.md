# Plan: Full BDCDemo Application

## Problem Statement
Build BDCDemo from scratch: .NET Aspire 10 orchestration, ASP.NET Core Minimal API with Products + Categories CRUD (vertical slice, CQRS, MediatR, FluentValidation, EF Core → SQL Server), Blazor WebAssembly frontend, and unit tests.

**Solution:** `BDC-Demo-CLI.sln` | **Namespace:** `BDCDemo` | **API port:** `5001` | **Web port:** `5000`

---

## Non-Negotiable Requirements

These are known pitfalls that MUST be implemented exactly as specified:

1. **`AddProblemDetails()`** — call `builder.Services.AddProblemDetails()` in API `Program.cs` before `app.UseExceptionHandler()` — otherwise throws `InvalidOperationException` at startup.
2. **`MigrateAsync()` on startup** — run inside a DI scope BEFORE `app.Run()` — Aspire creates the SQL Server container but does NOT run migrations.
3. **`launchSettings.json` for Web** — `src/BDCDemo.Web/Properties/launchSettings.json` must exist with `"applicationUrl": "http://localhost:5000"` — Aspire reads this for the dashboard URL.
4. **`ApiBaseUrl` config for Blazor WASM** — `src/BDCDemo.Web/wwwroot/appsettings.Development.json` must contain `{ "ApiBaseUrl": "http://localhost:5001" }`. Blazor WASM runs in the browser; Aspire service-discovery env vars are server-side only and invisible to WASM. `Program.cs` must read `builder.Configuration["ApiBaseUrl"]`.
5. **`#app` div** — keep `<div id="app" class="h-full">` with NO flex/centering classes — Blazor replaces children, not the element itself. Wrap loading spinner in an inner `<div>`.
6. **MediatR 12 pipeline** — `RequestHandlerDelegate<T>` takes NO arguments — use `await next()` not `await next(ct)`.
7. **bUnit fakes** — use inheritance (override `virtual` methods) NOT NSubstitute for concrete service classes.
8. **InternalsVisibleTo** — add `[assembly: InternalsVisibleTo("BDCDemo.Api.Tests")]` to `src/BDCDemo.Api/AssemblyInfo.cs` because handlers are `internal sealed class`.

---

## Step 1: Solution Scaffold

### 1.1 Create solution and projects

```bash
dotnet new sln -n BDC-Demo-CLI
dotnet new aspire-apphost -n BDCDemo.AppHost -o src/BDCDemo.AppHost
dotnet new aspire-servicedefaults -n BDCDemo.ServiceDefaults -o src/BDCDemo.ServiceDefaults
dotnet new webapi -n BDCDemo.Api -o src/BDCDemo.Api --no-openapi false
dotnet new blazorwasm -n BDCDemo.Web -o src/BDCDemo.Web
dotnet new classlib -n BDCDemo.Shared -o src/BDCDemo.Shared
dotnet new xunit -n BDCDemo.Api.Tests -o tests/BDCDemo.Api.Tests
dotnet new xunit -n BDCDemo.Web.Tests -o tests/BDCDemo.Web.Tests

dotnet sln add src/BDCDemo.AppHost/BDCDemo.AppHost.csproj
dotnet sln add src/BDCDemo.ServiceDefaults/BDCDemo.ServiceDefaults.csproj
dotnet sln add src/BDCDemo.Api/BDCDemo.Api.csproj
dotnet sln add src/BDCDemo.Web/BDCDemo.Web.csproj
dotnet sln add src/BDCDemo.Shared/BDCDemo.Shared.csproj
dotnet sln add tests/BDCDemo.Api.Tests/BDCDemo.Api.Tests.csproj
dotnet sln add tests/BDCDemo.Web.Tests/BDCDemo.Web.Tests.csproj
```

### 1.2 Project references

- `BDCDemo.AppHost` → `BDCDemo.Api`, `BDCDemo.Web` (Aspire project references)
- `BDCDemo.Api` → `BDCDemo.ServiceDefaults`, `BDCDemo.Shared`
- `BDCDemo.Web` → `BDCDemo.ServiceDefaults`, `BDCDemo.Shared`
- `BDCDemo.Api.Tests` → `BDCDemo.Api`
- `BDCDemo.Web.Tests` → `BDCDemo.Web`

### 1.3 NuGet packages

**BDCDemo.AppHost:**
- `Aspire.Hosting.AppHost` (already included via template)
- `Aspire.Hosting.SqlServer`

**BDCDemo.ServiceDefaults:**
- `Microsoft.Extensions.Http.Resilience`
- `Microsoft.Extensions.ServiceDiscovery`
- `OpenTelemetry.Exporter.OpenTelemetryProtocol`

**BDCDemo.Api:**
- `Aspire.Microsoft.EntityFrameworkCore.SqlServer`
- `MediatR` 12.x
- `FluentValidation` 11.x
- `FluentValidation.DependencyInjectionExtensions` 11.x
- `Microsoft.EntityFrameworkCore.Design`

**BDCDemo.Web:**
- (no extra packages beyond template)

**BDCDemo.Shared:**
- (no extra packages — plain classlib)

**BDCDemo.Api.Tests:**
- `xunit`
- `xunit.runner.visualstudio`
- `Microsoft.NET.Test.Sdk`
- `FluentAssertions` 7.x
- `NSubstitute` 5.x
- `Microsoft.EntityFrameworkCore.InMemory`

**BDCDemo.Web.Tests:**
- `xunit`
- `xunit.runner.visualstudio`
- `Microsoft.NET.Test.Sdk`
- `FluentAssertions` 7.x
- `bunit` 1.x
- `Microsoft.Extensions.DependencyInjection`

---

## Step 2: BDCDemo.Shared — DTOs

### File: `src/BDCDemo.Shared/Responses/CategoryResponse.cs`
```csharp
namespace BDCDemo.Shared.Responses;

public record CategoryResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
}
```

### File: `src/BDCDemo.Shared/Requests/CreateCategoryRequest.cs`
```csharp
namespace BDCDemo.Shared.Requests;

public record CreateCategoryRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
```

### File: `src/BDCDemo.Shared/Requests/UpdateCategoryRequest.cs`
```csharp
namespace BDCDemo.Shared.Requests;

public record UpdateCategoryRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
```

### File: `src/BDCDemo.Shared/Responses/ProductResponse.cs`
```csharp
namespace BDCDemo.Shared.Responses;

public record ProductResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public Guid? CategoryId { get; init; }
    public string? CategoryName { get; init; }
    public DateTime CreatedAt { get; init; }
}
```

### File: `src/BDCDemo.Shared/Requests/CreateProductRequest.cs`
```csharp
namespace BDCDemo.Shared.Requests;

public record CreateProductRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public Guid? CategoryId { get; init; }
}
```

### File: `src/BDCDemo.Shared/Requests/UpdateProductRequest.cs`
```csharp
namespace BDCDemo.Shared.Requests;

public record UpdateProductRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Price { get; init; }
    public int Stock { get; init; }
    public Guid? CategoryId { get; init; }
}
```

---

## Step 3: BDCDemo.Api — Data Layer

### File: `src/BDCDemo.Api/Data/Entities/Category.cs`
```csharp
namespace BDCDemo.Api.Data.Entities;

public class Category
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Product> Products { get; set; } = [];
}
```

### File: `src/BDCDemo.Api/Data/Entities/Product.cs`
```csharp
namespace BDCDemo.Api.Data.Entities;

public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

### File: `src/BDCDemo.Api/Data/AppDbContext.cs`
```csharp
using BDCDemo.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasOne(x => x.Category)
             .WithMany(c => c.Products)
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
```

### File: `src/BDCDemo.Api/Data/Migrations/` — Generate via EF tools after DB context is created
Use: `dotnet ef migrations add InitialCreate --project src/BDCDemo.Api --startup-project src/BDCDemo.Api`

---

## Step 4: BDCDemo.Api — Categories Feature (Vertical Slice)

### File: `src/BDCDemo.Api/Features/Categories/Commands/CreateCategoryCommand.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Api.Data.Entities;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record CreateCategoryCommand(string Name, string? Description) : IRequest<Guid>;

internal sealed class CreateCategoryCommandHandler(AppDbContext db) : IRequestHandler<CreateCategoryCommand, Guid>
{
    public async Task<Guid> Handle(CreateCategoryCommand command, CancellationToken ct)
    {
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            Description = command.Description,
            CreatedAt = DateTime.UtcNow
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return category.Id;
    }
}

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
    }
}
```

### File: `src/BDCDemo.Api/Features/Categories/Commands/UpdateCategoryCommand.cs`
```csharp
using BDCDemo.Api.Data;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record UpdateCategoryCommand(Guid Id, string Name, string? Description) : IRequest<bool>;

internal sealed class UpdateCategoryCommandHandler(AppDbContext db) : IRequestHandler<UpdateCategoryCommand, bool>
{
    public async Task<bool> Handle(UpdateCategoryCommand command, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([command.Id], ct);
        if (category is null) return false;
        category.Name = command.Name;
        category.Description = command.Description;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
    }
}
```

### File: `src/BDCDemo.Api/Features/Categories/Commands/DeleteCategoryCommand.cs`
```csharp
using BDCDemo.Api.Data;
using MediatR;

namespace BDCDemo.Api.Features.Categories.Commands;

public record DeleteCategoryCommand(Guid Id) : IRequest<bool>;

internal sealed class DeleteCategoryCommandHandler(AppDbContext db) : IRequestHandler<DeleteCategoryCommand, bool>
{
    public async Task<bool> Handle(DeleteCategoryCommand command, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([command.Id], ct);
        if (category is null) return false;
        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
```

### File: `src/BDCDemo.Api/Features/Categories/Queries/GetCategoryQuery.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Categories.Queries;

public record GetCategoryQuery(Guid Id) : IRequest<CategoryResponse?>;

internal sealed class GetCategoryQueryHandler(AppDbContext db) : IRequestHandler<GetCategoryQuery, CategoryResponse?>
{
    public async Task<CategoryResponse?> Handle(GetCategoryQuery query, CancellationToken ct)
    {
        return await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == query.Id)
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }
}
```

### File: `src/BDCDemo.Api/Features/Categories/Queries/GetAllCategoriesQuery.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Categories.Queries;

public record GetAllCategoriesQuery : IRequest<List<CategoryResponse>>;

internal sealed class GetAllCategoriesQueryHandler(AppDbContext db) : IRequestHandler<GetAllCategoriesQuery, List<CategoryResponse>>
{
    public async Task<List<CategoryResponse>> Handle(GetAllCategoriesQuery query, CancellationToken ct)
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);
    }
}
```

### File: `src/BDCDemo.Api/Features/Categories/CategoriesEndpoints.cs`
```csharp
using BDCDemo.Api.Features.Categories.Commands;
using BDCDemo.Api.Features.Categories.Queries;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using MediatR;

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
```

---

## Step 5: BDCDemo.Api — Products Feature (Vertical Slice)

### File: `src/BDCDemo.Api/Features/Products/Commands/CreateProductCommand.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Api.Data.Entities;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record CreateProductCommand(string Name, string? Description, decimal Price, int Stock, Guid? CategoryId) : IRequest<Guid>;

internal sealed class CreateProductCommandHandler(AppDbContext db) : IRequestHandler<CreateProductCommand, Guid>
{
    public async Task<Guid> Handle(CreateProductCommand command, CancellationToken ct)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = command.Name,
            Description = command.Description,
            Price = command.Price,
            Stock = command.Stock,
            CategoryId = command.CategoryId,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return product.Id;
    }
}

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Stock).GreaterThanOrEqualTo(0);
    }
}
```

### File: `src/BDCDemo.Api/Features/Products/Commands/UpdateProductCommand.cs`
```csharp
using BDCDemo.Api.Data;
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record UpdateProductCommand(Guid Id, string Name, string? Description, decimal Price, int Stock, Guid? CategoryId) : IRequest<bool>;

internal sealed class UpdateProductCommandHandler(AppDbContext db) : IRequestHandler<UpdateProductCommand, bool>
{
    public async Task<bool> Handle(UpdateProductCommand command, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([command.Id], ct);
        if (product is null) return false;
        product.Name = command.Name;
        product.Description = command.Description;
        product.Price = command.Price;
        product.Stock = command.Stock;
        product.CategoryId = command.CategoryId;
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Price).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Stock).GreaterThanOrEqualTo(0);
    }
}
```

### File: `src/BDCDemo.Api/Features/Products/Commands/DeleteProductCommand.cs`
```csharp
using BDCDemo.Api.Data;
using MediatR;

namespace BDCDemo.Api.Features.Products.Commands;

public record DeleteProductCommand(Guid Id) : IRequest<bool>;

internal sealed class DeleteProductCommandHandler(AppDbContext db) : IRequestHandler<DeleteProductCommand, bool>
{
    public async Task<bool> Handle(DeleteProductCommand command, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([command.Id], ct);
        if (product is null) return false;
        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
```

### File: `src/BDCDemo.Api/Features/Products/Queries/GetProductQuery.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Products.Queries;

public record GetProductQuery(Guid Id) : IRequest<ProductResponse?>;

internal sealed class GetProductQueryHandler(AppDbContext db) : IRequestHandler<GetProductQuery, ProductResponse?>
{
    public async Task<ProductResponse?> Handle(GetProductQuery query, CancellationToken ct)
    {
        return await db.Products
            .AsNoTracking()
            .Where(p => p.Id == query.Id)
            .Select(p => new ProductResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : null,
                CreatedAt = p.CreatedAt
            })
            .FirstOrDefaultAsync(ct);
    }
}
```

### File: `src/BDCDemo.Api/Features/Products/Queries/GetAllProductsQuery.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Features.Products.Queries;

public record GetAllProductsQuery : IRequest<List<ProductResponse>>;

internal sealed class GetAllProductsQueryHandler(AppDbContext db) : IRequestHandler<GetAllProductsQuery, List<ProductResponse>>
{
    public async Task<List<ProductResponse>> Handle(GetAllProductsQuery query, CancellationToken ct)
    {
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new ProductResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : null,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync(ct);
    }
}
```

### File: `src/BDCDemo.Api/Features/Products/ProductsEndpoints.cs`
```csharp
using BDCDemo.Api.Features.Products.Commands;
using BDCDemo.Api.Features.Products.Queries;
using BDCDemo.Shared.Requests;
using BDCDemo.Shared.Responses;
using MediatR;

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
```

---

## Step 6: BDCDemo.Api — ValidationBehaviour + Program.cs

### File: `src/BDCDemo.Api/Middleware/ValidationBehaviour.cs`
```csharp
using FluentValidation;
using MediatR;

namespace BDCDemo.Api.Middleware;

public sealed class ValidationBehaviour<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var failures = validators
            .SelectMany(v => v.Validate(request).Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();  // MediatR 12: no arguments to next()
    }
}
```

### File: `src/BDCDemo.Api/AssemblyInfo.cs`
```csharp
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("BDCDemo.Api.Tests")]
```

### File: `src/BDCDemo.Api/Program.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Api.Features.Categories;
using BDCDemo.Api.Features.Products;
using BDCDemo.Api.Middleware;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<AppDbContext>("sqldb");

builder.Services.AddProblemDetails();  // REQUIRED before UseExceptionHandler

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

builder.Services.AddOpenApi();
builder.Services.AddCors(opts =>
    opts.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Run migrations on startup (BEFORE app.Run)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseCors();

app.MapDefaultEndpoints();
app.MapOpenApi();

app.MapCategoriesEndpoints();
app.MapProductsEndpoints();

app.Run();

public partial class Program { }
```

### File: `src/BDCDemo.Api/appsettings.json`
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### File: `src/BDCDemo.Api/Properties/launchSettings.json`
```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5001",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

---

## Step 7: BDCDemo.AppHost — Aspire Orchestration

### File: `src/BDCDemo.AppHost/Program.cs`
```csharp
var builder = DistributedApplication.CreateBuilder(args);

var sqlServer = builder.AddSqlServer("sqlserver")
    .AddDatabase("sqldb");

var api = builder.AddProject<Projects.BDCDemo_Api>("api")
    .WithReference(sqlServer)
    .WaitFor(sqlServer);

var web = builder.AddProject<Projects.BDCDemo_Web>("web")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
```

---

## Step 8: BDCDemo.Web — Blazor WASM

### File: `src/BDCDemo.Web/Properties/launchSettings.json`
```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

### File: `src/BDCDemo.Web/wwwroot/appsettings.Development.json`
```json
{
  "ApiBaseUrl": "http://localhost:5001"
}
```

### File: `src/BDCDemo.Web/Program.cs`
```csharp
using BDCDemo.Web;
using BDCDemo.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5001";

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
builder.Services.AddScoped<CategoryApiService>();
builder.Services.AddScoped<ProductApiService>();

await builder.Build().RunAsync();
```

### File: `src/BDCDemo.Web/Services/CategoryApiService.cs`
```csharp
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
```

### File: `src/BDCDemo.Web/Services/ProductApiService.cs`
```csharp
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
```

### File: `src/BDCDemo.Web/wwwroot/index.html`
```html
<!DOCTYPE html>
<html lang="en" class="h-full">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>BDCDemo</title>
    <base href="/" />
    <link rel="stylesheet" href="app.css" />
    <link rel="stylesheet" href="BDCDemo.Web.styles.css" />
</head>
<body class="h-full">
    <div id="app" class="h-full">
        <div style="display:flex;justify-content:center;align-items:center;height:100%">
            <p>Loading...</p>
        </div>
    </div>
    <div id="blazor-error-ui">
        An unhandled error has occurred.
        <a href="" class="reload">Reload</a>
        <a class="dismiss">🗙</a>
    </div>
    <script src="_framework/blazor.webassembly.js"></script>
</body>
</html>
```

### Blazor Pages

**`src/BDCDemo.Web/Pages/Categories/CategoriesList.razor`**
```razor
@page "/categories"
@inject CategoryApiService ApiService
@inject NavigationManager Nav

<h1>Categories</h1>
@if (_isLoading) { <p>Loading...</p> }
else if (_error is not null) { <p>Error: @_error</p> }
else
{
    <a href="/categories/new">New Category</a>
    <table>
        <thead><tr><th>Name</th><th>Description</th><th>Actions</th></tr></thead>
        <tbody>
        @foreach (var cat in _categories)
        {
            <tr>
                <td>@cat.Name</td>
                <td>@cat.Description</td>
                <td>
                    <a href="/categories/@cat.Id">View</a>
                    <button @onclick="() => DeleteAsync(cat.Id)">Delete</button>
                </td>
            </tr>
        }
        </tbody>
    </table>
}

@code {
    private List<CategoryResponse> _categories = [];
    private bool _isLoading = true;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try { _categories = await ApiService.GetAllCategoriesAsync(); }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isLoading = false; }
    }

    private async Task DeleteAsync(Guid id)
    {
        try
        {
            await ApiService.DeleteCategoryAsync(id);
            _categories = _categories.Where(c => c.Id != id).ToList();
        }
        catch (Exception ex) { _error = ex.Message; }
    }
}
```

**`src/BDCDemo.Web/Pages/Categories/CategoryDetail.razor`**
```razor
@page "/categories/{Id:guid}"
@inject CategoryApiService ApiService
@inject NavigationManager Nav

@if (_isLoading) { <p>Loading...</p> }
else if (_error is not null) { <p>Error: @_error</p> }
else if (_category is not null)
{
    <h1>@_category.Name</h1>
    <p>@_category.Description</p>
    <a href="/categories">Back</a>
}

@code {
    [Parameter] public Guid Id { get; set; }
    private CategoryResponse? _category;
    private bool _isLoading = true;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try { _category = await ApiService.GetCategoryAsync(Id); }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isLoading = false; }
    }
}
```

**`src/BDCDemo.Web/Pages/Categories/CreateCategory.razor`**
```razor
@page "/categories/new"
@inject CategoryApiService ApiService
@inject NavigationManager Nav

<h1>New Category</h1>
<EditForm Model="_form" OnValidSubmit="HandleSubmit">
    <DataAnnotationsValidator />
    <div>
        <label>Name</label>
        <InputText @bind-Value="_form.Name" />
    </div>
    <div>
        <label>Description</label>
        <InputText @bind-Value="_form.Description" />
    </div>
    <button type="submit" disabled="@_isSubmitting">Save</button>
    <a href="/categories">Cancel</a>
</EditForm>
@if (_error is not null) { <p>@_error</p> }

@code {
    private CreateCategoryModel _form = new();
    private bool _isSubmitting;
    private string? _error;

    private async Task HandleSubmit()
    {
        _isSubmitting = true;
        try
        {
            var request = new CreateCategoryRequest { Name = _form.Name, Description = _form.Description };
            var id = await ApiService.CreateCategoryAsync(request);
            Nav.NavigateTo($"/categories/{id}");
        }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isSubmitting = false; }
    }

    private class CreateCategoryModel
    {
        [System.ComponentModel.DataAnnotations.Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
```

**`src/BDCDemo.Web/Pages/Products/ProductsList.razor`**
```razor
@page "/products"
@inject ProductApiService ApiService
@inject NavigationManager Nav

<h1>Products</h1>
@if (_isLoading) { <p>Loading...</p> }
else if (_error is not null) { <p>Error: @_error</p> }
else
{
    <a href="/products/new">New Product</a>
    <table>
        <thead><tr><th>Name</th><th>Price</th><th>Stock</th><th>Category</th><th>Actions</th></tr></thead>
        <tbody>
        @foreach (var p in _products)
        {
            <tr>
                <td>@p.Name</td>
                <td>@p.Price.ToString("C")</td>
                <td>@p.Stock</td>
                <td>@(p.CategoryName ?? "-")</td>
                <td>
                    <a href="/products/@p.Id">View</a>
                    <button @onclick="() => DeleteAsync(p.Id)">Delete</button>
                </td>
            </tr>
        }
        </tbody>
    </table>
}

@code {
    private List<ProductResponse> _products = [];
    private bool _isLoading = true;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try { _products = await ApiService.GetAllProductsAsync(); }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isLoading = false; }
    }

    private async Task DeleteAsync(Guid id)
    {
        try
        {
            await ApiService.DeleteProductAsync(id);
            _products = _products.Where(p => p.Id != id).ToList();
        }
        catch (Exception ex) { _error = ex.Message; }
    }
}
```

**`src/BDCDemo.Web/Pages/Products/ProductDetail.razor`**
```razor
@page "/products/{Id:guid}"
@inject ProductApiService ApiService
@inject NavigationManager Nav

@if (_isLoading) { <p>Loading...</p> }
else if (_error is not null) { <p>Error: @_error</p> }
else if (_product is not null)
{
    <h1>@_product.Name</h1>
    <p>Price: @_product.Price.ToString("C")</p>
    <p>Stock: @_product.Stock</p>
    <p>Category: @(_product.CategoryName ?? "None")</p>
    <p>@_product.Description</p>
    <a href="/products">Back</a>
}

@code {
    [Parameter] public Guid Id { get; set; }
    private ProductResponse? _product;
    private bool _isLoading = true;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try { _product = await ApiService.GetProductAsync(Id); }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isLoading = false; }
    }
}
```

**`src/BDCDemo.Web/Pages/Products/CreateProduct.razor`**
```razor
@page "/products/new"
@inject ProductApiService ProductApi
@inject CategoryApiService CategoryApi
@inject NavigationManager Nav

<h1>New Product</h1>
<EditForm Model="_form" OnValidSubmit="HandleSubmit">
    <DataAnnotationsValidator />
    <div>
        <label>Name</label>
        <InputText @bind-Value="_form.Name" />
    </div>
    <div>
        <label>Description</label>
        <InputText @bind-Value="_form.Description" />
    </div>
    <div>
        <label>Price</label>
        <InputNumber @bind-Value="_form.Price" />
    </div>
    <div>
        <label>Stock</label>
        <InputNumber @bind-Value="_form.Stock" />
    </div>
    <div>
        <label>Category</label>
        <InputSelect @bind-Value="_form.CategoryId">
            <option value="">-- None --</option>
            @foreach (var cat in _categories)
            {
                <option value="@cat.Id">@cat.Name</option>
            }
        </InputSelect>
    </div>
    <button type="submit" disabled="@_isSubmitting">Save</button>
    <a href="/products">Cancel</a>
</EditForm>
@if (_error is not null) { <p>@_error</p> }

@code {
    private CreateProductModel _form = new();
    private List<CategoryResponse> _categories = [];
    private bool _isSubmitting;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try { _categories = await CategoryApi.GetAllCategoriesAsync(); }
        catch { /* non-fatal */ }
    }

    private async Task HandleSubmit()
    {
        _isSubmitting = true;
        try
        {
            var request = new CreateProductRequest
            {
                Name = _form.Name,
                Description = _form.Description,
                Price = _form.Price,
                Stock = _form.Stock,
                CategoryId = _form.CategoryId == Guid.Empty ? null : _form.CategoryId
            };
            var id = await ProductApi.CreateProductAsync(request);
            Nav.NavigateTo($"/products/{id}");
        }
        catch (Exception ex) { _error = ex.Message; }
        finally { _isSubmitting = false; }
    }

    private class CreateProductModel
    {
        [System.ComponentModel.DataAnnotations.Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        [System.ComponentModel.DataAnnotations.Range(0, double.MaxValue)]
        public decimal Price { get; set; }
        [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
        public int Stock { get; set; }
        public Guid? CategoryId { get; set; }
    }
}
```

### Blazor Layout

**`src/BDCDemo.Web/Layout/MainLayout.razor`**
```razor
@inherits LayoutComponentBase

<div class="page">
    <div class="sidebar">
        <NavMenu />
    </div>
    <main>
        <article class="content px-4">
            @Body
        </article>
    </main>
</div>
```

**`src/BDCDemo.Web/Layout/NavMenu.razor`**
```razor
<nav>
    <NavLink href="" Match="NavLinkMatch.All">Home</NavLink>
    <NavLink href="products">Products</NavLink>
    <NavLink href="categories">Categories</NavLink>
</nav>
```

---

## Step 9: Unit Tests — API

### File: `tests/BDCDemo.Api.Tests/Features/Categories/CreateCategoryCommandHandlerTests.cs`
```csharp
using BDCDemo.Api.Data;
using BDCDemo.Api.Features.Categories.Commands;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Tests.Features.Categories;

public class CreateCategoryCommandHandlerTests
{
    private static AppDbContext CreateDb()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opts);
    }

    [Fact]
    public async Task Handle_ValidCommand_ShouldCreateCategoryAndReturnId()
    {
        // Arrange
        await using var db = CreateDb();
        var handler = new CreateCategoryCommandHandler(db);
        var command = new CreateCategoryCommand("Electronics", "Electronic items");

        // Act
        var id = await handler.Handle(command, CancellationToken.None);

        // Assert
        id.Should().NotBeEmpty();
        var saved = await db.Categories.FindAsync(id);
        saved.Should().NotBeNull();
        saved!.Name.Should().Be("Electronics");
    }

    // Additional tests: empty name should fail validator, etc.
}
```

Create similar test classes for:
- `UpdateCategoryCommandHandlerTests`
- `DeleteCategoryCommandHandlerTests`
- `GetCategoryQueryHandlerTests`
- `GetAllCategoriesQueryHandlerTests`
- `CreateProductCommandHandlerTests`
- `UpdateProductCommandHandlerTests`
- `DeleteProductCommandHandlerTests`
- `GetProductQueryHandlerTests`
- `GetAllProductsQueryHandlerTests`

Aim for at least 4 test methods per handler = 36+ tests total.

### File: `tests/BDCDemo.Api.Tests/TestHelpers/DbContextFactory.cs`
```csharp
using BDCDemo.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Tests.TestHelpers;

public static class DbContextFactory
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
```

---

## Step 10: Unit Tests — Blazor (bUnit)

Use inheritance-based fakes (NOT NSubstitute) because service classes are concrete:

```csharp
// tests/BDCDemo.Web.Tests/Fakes/FakeCategoryApiService.cs
using BDCDemo.Web.Services;
using BDCDemo.Shared.Responses;
using BDCDemo.Shared.Requests;

namespace BDCDemo.Web.Tests.Fakes;

public class FakeCategoryApiService : CategoryApiService
{
    public FakeCategoryApiService() : base(null!) { }
    public List<CategoryResponse> Categories { get; set; } = [];

    public override Task<List<CategoryResponse>> GetAllCategoriesAsync(CancellationToken ct = default)
        => Task.FromResult(Categories);
}
```

Test example:
```csharp
// tests/BDCDemo.Web.Tests/Pages/CategoriesListTests.cs
using BDCDemo.Web.Pages.Categories;
using BDCDemo.Web.Tests.Fakes;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

public class CategoriesListTests : TestContext
{
    [Fact]
    public void CategoriesList_WhenCategoriesExist_RendersRows()
    {
        var fake = new FakeCategoryApiService();
        fake.Categories = [new() { Id = Guid.NewGuid(), Name = "Electronics" }];
        Services.AddScoped<CategoryApiService>(_ => fake);

        var cut = RenderComponent<CategoriesList>();

        cut.Markup.Should().Contain("Electronics");
    }
}
```

---

## Step 11: EF Core Migration

After all entity/DbContext files are created, generate the migration:
```bash
cd /path/to/solution
dotnet ef migrations add InitialCreate --project src/BDCDemo.Api --startup-project src/BDCDemo.Api
```

This produces files in `src/BDCDemo.Api/Data/Migrations/`.

---

## Notes

- Delete the default `Class1.cs` from `BDCDemo.Shared`
- Remove template boilerplate from `BDCDemo.Api` (WeatherForecast, etc.)
- Remove template boilerplate from `BDCDemo.Web` (Counter, Weather pages, etc.)
- The `App.razor` and `Routes.razor` in `BDCDemo.Web` should be kept from the template
- Add `@using BDCDemo.Shared.Responses` and `@using BDCDemo.Shared.Requests` and `@using BDCDemo.Web.Services` to `_Imports.razor`
