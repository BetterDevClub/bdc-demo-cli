---
applyTo: 'src/BDCDemo.Api/**'
---

# BDCDemo Backend — Developer's Guide

Conventions and patterns for the **ASP.NET Core Minimal API** backend (`src/BDCDemo.Api/`).

## 1. Core Technologies

| Technology | Role |
|---|---|
| .NET 10 + ASP.NET Core Minimal API | HTTP API host |
| MediatR | CQRS mediator — decouples endpoints from handlers |
| Entity Framework Core 10 | Data access (SQL Server) |
| FluentValidation | Input validation via pipeline behaviour |
| Microsoft.Identity.Web | Entra ID / JWT authentication |
| Serilog | Structured logging |
| Aspire ServiceDefaults | OTEL, health checks, service discovery |

## 2. Architecture — Vertical Slice

Each feature lives entirely in `Features/{Feature}/`:

```
src/BDCDemo.Api/Features/
└── {Feature}/
    ├── {Feature}Endpoints.cs       ← Minimal API endpoint registration
    ├── Commands/
    │   ├── Create{Entity}Command.cs     ← record + handler + validator
    │   └── Update{Entity}Command.cs
    ├── Queries/
    │   └── Get{Entity}Query.cs          ← record + handler
    └── Validators/
        └── Create{Entity}CommandValidator.cs
```

Shared EF Core infrastructure lives at:

```
src/BDCDemo.Api/
├── Data/
│   ├── AppDbContext.cs
│   ├── Migrations/
│   └── EntityConfiguration/
│       └── {Entity}Configuration.cs
├── Middleware/
├── Extensions/
└── Program.cs
```

## 3. CQRS Patterns

### Commands (write operations)

```csharp
// File: Features/{Feature}/Commands/Create{Entity}Command.cs
namespace BDCDemo.Api.Features.{Feature}.Commands;

public record Create{Entity}Command(/* properties */) : IRequest<Guid>;

internal sealed class Create{Entity}CommandHandler(AppDbContext db)
    : IRequestHandler<Create{Entity}Command, Guid>
{
    public async Task<Guid> Handle(Create{Entity}Command command, CancellationToken ct)
    {
        var entity = new {Entity} { /* map from command */ };
        db.{Entities}.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }
}
```

**Command rules:**
- Returns only what the caller strictly needs: new `Guid`, status enum, or `Unit`
- Never queries DB after `SaveChangesAsync` to build a rich response — issue a separate query
- Always paired with a FluentValidation validator

### Queries (read operations)

```csharp
// File: Features/{Feature}/Queries/Get{Entity}Query.cs
namespace BDCDemo.Api.Features.{Feature}.Queries;

public record Get{Entity}Query(Guid Id) : IRequest<{Entity}Response?>;

internal sealed class Get{Entity}QueryHandler(AppDbContext db)
    : IRequestHandler<Get{Entity}Query, {Entity}Response?>
{
    public async Task<{Entity}Response?> Handle(Get{Entity}Query query, CancellationToken ct)
    {
        return await db.{Entities}
            .AsNoTracking()
            .Where(e => e.Id == query.Id)
            .Select(e => new {Entity}Response { /* mapping */ })
            .FirstOrDefaultAsync(ct);
    }
}
```

**Query rules:**
- Read-only — `.AsNoTracking()` always, no `SaveChangesAsync`
- Map to response DTOs from `BDCDemo.Shared` — never return EF entities directly
- No side effects

### Validators

```csharp
// Paired with every command that accepts external input
public sealed class Create{Entity}CommandValidator : AbstractValidator<Create{Entity}Command>
{
    public Create{Entity}CommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Id).NotEmpty();
    }
}
```

## 4. Endpoint Registration

```csharp
// File: Features/{Feature}/{Feature}Endpoints.cs
namespace BDCDemo.Api.Features.{Feature};

public static class {Feature}Endpoints
{
    public static IEndpointRouteBuilder Map{Feature}Endpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/{feature}")
            .WithTags("{Feature}")
            .RequireAuthorization();

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new Get{Entity}Query(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        })
        .WithName("Get{Entity}")
        .Produces<{Entity}Response>()
        .Produces(404);

        group.MapPost("/", async (Create{Entity}Request request, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(new Create{Entity}Command(/* map from request */), ct);
            return Results.CreatedAtRoute("Get{Entity}", new { id }, id);
        })
        .WithName("Create{Entity}")
        .Produces<Guid>(201)
        .Produces<ValidationProblemDetails>(400);

        return app;
    }
}
```

Register in `Program.cs`:
```csharp
app.Map{Feature}Endpoints();
```

## 5. Program.cs Bootstrap Pattern

```csharp
var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults (OTEL, health checks, service discovery)
builder.AddServiceDefaults();

// Application Insights (via Aspire or direct)
builder.Services.AddApplicationInsightsTelemetry();

// EF Core + Azure SQL
builder.AddSqlServerDbContext<AppDbContext>("sqldb");

// Auth
builder.Services.AddMicrosoftIdentityWebApiAuthentication(builder.Configuration);

// MediatR + FluentValidation
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

// OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultEndpoints(); // Aspire health/alive endpoints
app.MapOpenApi();

// Feature endpoint registration
app.Map{Feature1}Endpoints();
app.Map{Feature2}Endpoints();

app.Run();
```

## 6. Data Mapping

**No AutoMapper.** All mappings use explicit LINQ projections or extension methods.

```csharp
// ✅ Inline LINQ projection in query handlers
.Select(e => new {Entity}Response
{
    Id = e.Id,
    Name = e.Name,
    CreatedAt = e.CreatedAt
})

// ✅ Static extension method for reusable mappings
public static class {Entity}Mappings
{
    public static {Entity}Response To{Entity}Response(this {Entity} entity) =>
        new() { Id = entity.Id, Name = entity.Name };
}

// ❌ Never
var dto = mapper.Map<{Entity}Response>(entity);
var dto = entity.Adapt<{Entity}Response>();
```

## 7. EF Core Conventions

- Single `AppDbContext` shared across features (or per-module if growing)
- Entity configurations in `Data/EntityConfiguration/{Entity}Configuration.cs`
- Migrations via `dotnet ef migrations add {Name} --project src/BDCDemo.Api`
- Use `HasConversion` for enums stored as strings
- `Owned()` for value objects

## 8. Authentication & Authorization

- All routes require authorization by default via `.RequireAuthorization()` on the group
- Opt out with `.AllowAnonymous()` only for public endpoints (health, OIDC metadata)
- JWT claims accessible via `HttpContext.User`
- Use `[Authorize(Policy = "PolicyName")]` for fine-grained policies

## 9. Validation Pipeline

Register the MediatR pipeline behaviour:

```csharp
// ValidationBehaviour.cs
public sealed class ValidationBehaviour<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var failures = validators
            .SelectMany(v => v.Validate(request).Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();
    }
}
```

## 10. Coding Conventions

- File-scoped namespaces: `namespace BDCDemo.Api.Features.{Feature}.Commands;`
- `record` for commands, queries, DTOs
- `internal sealed class` for handlers
- Private fields: `_camelCase`
- No `Console.WriteLine` — always use `ILogger<T>`
- Async all the way — no `.Result`, no `.Wait()`

## 11. Testing (API)

```csharp
// File: tests/BDCDemo.Api.Tests/Features/{Feature}/{Handler}Tests.cs
public class Get{Entity}QueryHandlerTests
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly Get{Entity}QueryHandler _sut;

    public Get{Entity}QueryHandlerTests()
    {
        _sut = new Get{Entity}QueryHandler(_db);
    }

    [Fact]
    public async Task Handle_When{Entity}Exists_ShouldReturn{Entity}Response()
    {
        // Arrange
        var entity = new {Entity}Builder().Build();
        _db.{Entities}.Add(entity);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.Handle(new Get{Entity}Query(entity.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(entity.Id);
    }
}
```
