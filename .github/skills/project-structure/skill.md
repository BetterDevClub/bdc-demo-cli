---
name: project-structure
description: Folder organization, naming conventions, and layer boundaries for the AspireApp stack — .NET Aspire AppHost, ASP.NET Core Minimal API (vertical slices), Blazor WebAssembly, and shared contracts. Detects existing patterns first, enforces consistency.
---

# Project Structure — AspireApp

Establishes and maintains consistent folder organization for the full AspireApp stack.

## Philosophy

1. **Detect, don't dictate** — analyze existing patterns before suggesting locations
2. **Vertical slices on the API** — each feature owns its handlers, endpoints, and validators
3. **Shared contracts only** — `AspireApp.Shared` contains DTOs only, no logic or EF entities
4. **Layer discipline** — Handlers → DbContext → EF entities; never reverse

---

## Solution Layout

```
AspireApp.sln
├── src/
│   ├── AspireApp.AppHost/               ← .NET Aspire orchestration (dev entry point)
│   │   ├── Program.cs                   ← All service wiring: sql, api, web references
│   │   └── Properties/launchSettings.json
│   ├── AspireApp.ServiceDefaults/       ← Shared Aspire defaults (OTEL, health, resilience)
│   │   └── Extensions.cs
│   ├── AspireApp.Api/                   ← ASP.NET Core Minimal API
│   │   ├── Features/
│   │   │   └── {Feature}/
│   │   │       ├── {Feature}Endpoints.cs
│   │   │       ├── Commands/
│   │   │       │   └── {Action}{Entity}Command.cs   ← record + handler + validator
│   │   │       └── Queries/
│   │   │           └── Get{Entity}Query.cs           ← record + handler
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── Migrations/              ← EF Core migrations
│   │   │   └── EntityConfiguration/
│   │   │       └── {Entity}Configuration.cs
│   │   ├── Middleware/
│   │   ├── Extensions/
│   │   └── Program.cs
│   ├── AspireApp.Web/                   ← Blazor WebAssembly
│   │   ├── Pages/
│   │   │   ├── Home.razor
│   │   │   └── {Feature}/
│   │   │       ├── {Feature}List.razor
│   │   │       └── {Feature}Detail.razor
│   │   ├── Components/
│   │   │   ├── Layout/
│   │   │   │   ├── MainLayout.razor
│   │   │   │   └── NavMenu.razor
│   │   │   └── Shared/
│   │   │       ├── LoadingSpinner.razor
│   │   │       └── ErrorMessage.razor
│   │   ├── Services/
│   │   │   └── {Feature}ApiService.cs  ← Typed HttpClient wrapper per feature
│   │   ├── Auth/
│   │   │   └── CustomAuthorizationMessageHandler.cs
│   │   ├── wwwroot/
│   │   └── Program.cs
│   └── AspireApp.Shared/               ← Shared request/response DTOs only
│       ├── Requests/
│       │   └── {Action}{Entity}Request.cs
│       └── Responses/
│           └── {Entity}Response.cs
├── tests/
│   ├── AspireApp.Api.Tests/            ← xUnit + NSubstitute + FluentAssertions
│   │   └── Features/
│   │       └── {Feature}/
│   │           └── {Handler}Tests.cs
│   ├── AspireApp.Web.Tests/            ← xUnit + bUnit + FluentAssertions
│   │   └── Components/
│   │       └── {ComponentName}Tests.cs
│   └── AspireApp.Integration.Tests/   ← Aspire testing host (DistributedApplicationTestingBuilder)
│       └── {Feature}IntegrationTests.cs
└── infrastructure/
    ├── azure.yaml                      ← azd manifest
    ├── main.bicep
    ├── main.parameters.json
    └── modules/
        ├── app-service.bicep
        ├── static-web-app.bicep
        ├── sql.bicep
        ├── app-insights.bicep
        └── key-vault.bicep
```

---

## Naming Conventions

### Files and Classes

| Component | Convention | Example |
|---|---|---|
| API Command | `{Action}{Entity}Command.cs` | `CreateProductCommand.cs` |
| API Query | `Get{Entity}{Qualifier}Query.cs` | `GetProductDetailsQuery.cs` |
| Endpoint class | `{Feature}Endpoints.cs` | `ProductsEndpoints.cs` |
| Validator | `{Command}Validator` (in same file) | `CreateProductCommandValidator` |
| Request DTO | `{Action}{Entity}Request.cs` | `CreateProductRequest.cs` |
| Response DTO | `{Entity}Response.cs` | `ProductResponse.cs` |
| EF entity | `{Entity}.cs` in `Data/` or `Features/{Feature}/` | `Product.cs` |
| EF config | `{Entity}Configuration.cs` | `ProductConfiguration.cs` |
| API service (Blazor) | `{Feature}ApiService.cs` | `ProductsApiService.cs` |
| Blazor page | `{Feature}List.razor`, `{Feature}Detail.razor` | `ProductsList.razor` |
| Blazor component | `{Description}.razor` (PascalCase noun) | `ProductCard.razor` |
| Migration | `{YYYYMMDD}_{PascalCaseDescription}` | `20260310_AddProductsTable` |

### Namespaces

```csharp
// API command
namespace AspireApp.Api.Features.Products.Commands;

// API query
namespace AspireApp.Api.Features.Products.Queries;

// API endpoints
namespace AspireApp.Api.Features.Products;

// Shared request
namespace AspireApp.Shared.Requests;

// Shared response
namespace AspireApp.Shared.Responses;

// Blazor page/component
namespace AspireApp.Web.Pages.Products;
namespace AspireApp.Web.Components.Shared;

// Blazor service
namespace AspireApp.Web.Services;
```

---

## Boundary Rules

### Rule 1: AspireApp.Shared Contains Only Records

```csharp
// ✅ Simple record DTO
namespace AspireApp.Shared.Responses;
public record ProductResponse(Guid Id, string Name, decimal Price, DateTimeOffset CreatedAt);

// ❌ EF entity in Shared
public class Product { [Key] public Guid Id { get; set; } ... }  // NEVER in Shared

// ❌ Business logic in Shared
public record ProductResponse(...) {
    public bool IsExpensive => Price > 1000; // Logic belongs in domain layer
}
```

### Rule 2: No HttpClient in Blazor Components

```razor
@* ❌ Direct injection in component *@
@inject HttpClient Http

@* ✅ Use typed service in pages, pass data via [Parameter] to components *@
@inject ProductsApiService ApiService
```

### Rule 3: No EF Entity in API Response

```csharp
// ❌ Handler returns EF entity
return await db.Products.FindAsync(id);

// ✅ Project to shared DTO
return await db.Products
    .AsNoTracking()
    .Select(p => new ProductResponse(p.Id, p.Name, p.Price, p.CreatedAt))
    .FirstOrDefaultAsync(ct);
```

### Rule 4: Validators Paired with Commands

Every command that accepts external input must have a validator in the same file:

```csharp
// In Commands/CreateProductCommand.cs
public record CreateProductCommand(string Name, decimal Price) : IRequest<Guid>;
// handler...

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Price).GreaterThan(0);
    }
}
```

---

## Auto-Detection Checklist

Before creating any file, detect:

```
[structure] Detecting context...
[structure] → Affected projects: {Api | Web | Shared | AppHost}
[structure] → Feature area: {Feature name}
[structure] → Similar files found: {paths}
[structure] → Will enforce: {detected patterns}
```

### On Creating a New API Feature

```
[structure] Creating: Products CRUD

[structure] Suggested locations:
  Command:   src/AspireApp.Api/Features/Products/Commands/CreateProductCommand.cs
  Query:     src/AspireApp.Api/Features/Products/Queries/GetProductQuery.cs
  Endpoints: src/AspireApp.Api/Features/Products/ProductsEndpoints.cs
  Request:   src/AspireApp.Shared/Requests/CreateProductRequest.cs
  Response:  src/AspireApp.Shared/Responses/ProductResponse.cs

[structure] Checklist:
  ✓ Command is a record implementing IRequest<Guid>
  ✓ Query handler uses AsNoTracking()
  ✓ Endpoint group has .RequireAuthorization()
  ✓ Validator in same file as command
  ✓ Endpoints registered in Program.cs
```

### On Creating a New Blazor Page + Service

```
[structure] Creating: Products list page

[structure] Suggested locations:
  Page:    src/AspireApp.Web/Pages/Products/ProductsList.razor
  Service: src/AspireApp.Web/Services/ProductsApiService.cs

[structure] Checklist:
  ✓ @attribute [Authorize] on page
  ✓ Loading/error/success states in @code
  ✓ HttpClient via typed service (not @inject HttpClient)
  ✓ Service registered in Program.cs
```

---

## Quick Reference

```
┌─────────────────────────────────────────────────────────────┐
│  STRUCTURE CHECKLIST                                        │
├─────────────────────────────────────────────────────────────┤
│  New API Command:                                           │
│  □ record implementing IRequest<T>                          │
│  □ In Features/{Feature}/Commands/                          │
│  □ Validator in same file                                   │
│  □ Returns Guid, status, or Unit only                       │
│                                                             │
│  New API Query:                                             │
│  □ record implementing IRequest<T>                          │
│  □ In Features/{Feature}/Queries/                           │
│  □ Handler uses .AsNoTracking()                             │
│  □ Returns DTO from AspireApp.Shared                        │
│                                                             │
│  New API Endpoint:                                          │
│  □ In Features/{Feature}/{Feature}Endpoints.cs              │
│  □ .RequireAuthorization() on MapGroup                      │
│  □ .Produces<T>() documented                                │
│  □ .WithName() set                                          │
│  □ Registered in Program.cs                                 │
│                                                             │
│  New Blazor Page:                                           │
│  □ In Pages/{Feature}/                                      │
│  □ @attribute [Authorize] present                           │
│  □ Loading + error + success states                         │
│  □ Uses typed ApiService (not HttpClient directly)          │
│                                                             │
│  New Shared DTO:                                            │
│  □ In AspireApp.Shared/{Requests|Responses}/                │
│  □ record type                                              │
│  □ No EF entities, no business logic                        │
└─────────────────────────────────────────────────────────────┘
```
