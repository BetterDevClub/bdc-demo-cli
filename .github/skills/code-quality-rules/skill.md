---
name: code-quality-rules
description: Code quality standards for the AspireApp stack — CQRS integrity, Blazor conventions, mapping patterns, test quality, and security gates that complement automated tooling.
---

# Code Quality Rules — AspireApp

Design principles and quality standards for the full stack that **cannot be automated by linters** — CQRS integrity, Blazor patterns, mapping correctness, and security boundaries.

## What This Skill Covers vs Tooling

| Concern | This Skill | Tooling |
|---|---|---|
| File-scoped namespaces | ❌ | ✅ `.editorconfig` |
| Nullable reference warnings | ❌ | ✅ `<Nullable>enable</Nullable>` |
| **CQRS boundary violations** | ✅ | ❌ |
| **AutoMapper usage** | ✅ | ❌ |
| **EF entity in Shared** | ✅ | ❌ |
| **Missing authorization** | ✅ | ❌ |
| **HttpClient in Blazor components** | ✅ | ❌ |
| **Handler responsibility creep** | ✅ | ❌ |
| **Blazor error state missing** | ✅ | ❌ |
| **Test quality** | ✅ | ❌ |

---

## 1. CQRS Boundary Integrity

```
ASK: "Does this handler both read AND write data?"

BAD: A command handler that queries to build a rich response after mutation
     A query handler that changes any state or sends messages

GOOD: Command → mutate → return Guid / Unit / status enum
      Query → read-only (.AsNoTracking) → return response DTO
```

**Command rules:**
- Returns only what the caller strictly needs: new `Guid`, status enum, or `Unit`
- Never queries DB after `SaveChangesAsync` — issue a separate query call
- Always paired with a FluentValidation validator

**Query rules:**
- `.AsNoTracking()` on all queries
- Maps to response DTOs in `AspireApp.Shared` — never returns EF entities
- No `SaveChangesAsync`, no event publishing, no side effects

```
[quality] Checking CreateProductCommandHandler...
[quality] ⚠ Handler queries DB after SaveChanges to build response (lines 20-35)
[quality] → Return only the new ProductId; let caller issue a GET query
```

---

## 2. No AutoMapper — Explicit Projections Only

```csharp
// ❌ NEVER — AutoMapper
var dto = mapper.Map<ProductResponse>(product);

// ❌ NEVER — Mapster or other reflection mappers
var dto = product.Adapt<ProductResponse>();

// ✅ ALWAYS — inline LINQ projection
.Select(p => new ProductResponse(p.Id, p.Name, p.Price, p.CreatedAt))

// ✅ ACCEPTABLE — explicit extension method (for reuse)
public static ProductResponse ToProductResponse(this Product product) =>
    new(product.Id, product.Name, product.Price, product.CreatedAt);
```

**Detection:**
```
[quality] Checking ProductQueryHandler.cs...
[quality] ✗ CRITICAL: mapper.Map<ProductResponse> found (line 18)
[quality] → Replace with inline LINQ .Select() projection
```

---

## 3. AspireApp.Shared Boundary

`AspireApp.Shared` is the public API surface between server and client. It must stay clean.

```csharp
// ❌ EF entity in Shared
public class Product { [Key] public Guid Id ... } // NEVER in Shared

// ❌ Business logic in Shared
public record ProductResponse(...) { public bool IsDiscounted => Price < 10; }

// ❌ Service dependencies in Shared
public class ProductService { ... }

// ✅ Simple immutable record
public record ProductResponse(Guid Id, string Name, decimal Price, DateTimeOffset CreatedAt);
```

---

## 4. Blazor Authorization

Every page that displays user or business data must be protected:

```razor
@* ❌ Missing authorization *@
@page "/products"
@inject ProductsApiService ApiService

@* ✅ Authorized page *@
@page "/products"
@attribute [Authorize]
@inject ProductsApiService ApiService
```

Missing `@attribute [Authorize]` on a data-displaying page is a **Critical** violation.

---

## 5. Blazor HttpClient Discipline

HttpClient must never be injected directly into reusable components:

```razor
@* ❌ Direct HttpClient in component — creates coupling and testing difficulty *@
@inject HttpClient Http

@* ✅ Typed service injected in page, data passed via [Parameter] *@
@inject ProductsApiService ApiService
```

**Pattern for pages:**
```razor
@inject ProductsApiService ApiService  @* ✅ in pages *@
```

**Pattern for components:**
```razor
@* No injection — receives data via parameters *@
[Parameter, EditorRequired] public ProductResponse Product { get; set; } = default!;
```

---

## 6. Blazor Error Handling

Every page that calls an API must handle all three states:

```razor
@* ❌ Missing error and loading states *@
@foreach (var item in _items) { ... }

@* ✅ All three states handled *@
@if (_isLoading)
{
    <LoadingSpinner />
}
else if (_error is not null)
{
    <ErrorMessage Message="@_error" />
}
else
{
    @foreach (var item in _items) { ... }
}
```

Never show raw exception messages to users:
```csharp
// ❌ Leaks internals
_error = ex.ToString();

// ✅ Safe user message + log internally
Logger.LogError(ex, "Failed to load products");
_error = "Failed to load products. Please try again.";
```

---

## 7. Handler Single Responsibility

```
ASK: "If I describe what this handler does, do I use 'and'?"

BAD: "Creates a product AND sends an email AND updates a counter"
→ Split: handler creates product, domain event triggers email and counter

GOOD: "Creates a product and returns its ID"
```

**Signs of handler bloat:**
- Constructor has 4+ injected dependencies
- Handler body exceeds ~60 lines
- Contains `if/else` for fundamentally different paths
- Directly calls external HTTP services (delegate to domain services)

---

## 8. API Endpoint Authorization

All endpoint groups must use `.RequireAuthorization()`:

```csharp
// ❌ No authorization
var group = app.MapGroup("/products").WithTags("Products");

// ✅ Required
var group = app.MapGroup("/products")
    .WithTags("Products")
    .RequireAuthorization();      // ← mandatory

// ✅ Explicit opt-out for public endpoints only
group.MapGet("/public-catalog", ...)
    .AllowAnonymous();             // ← explicit and visible
```

---

## 9. Naming as Documentation

```csharp
// ❌ Generic
var result = await service.Process(data, ct);
if (Check(result)) { ... }

// ✅ Self-documenting
var createdProductId = await sender.Send(new CreateProductCommand(req.Name, req.Price), ct);
if (createdProductId == Guid.Empty) { ... }
```

**Naming checklist:**
- [ ] Can a new developer understand without asking?
- [ ] Does the name describe WHAT, not HOW?
- [ ] Not generic: avoid `data`, `result`, `temp`, `obj`, `item`
- [ ] Commands: `{Action}{Entity}Command` — e.g., `CreateProductCommand`
- [ ] Queries: `Get{Entity}{Qualifier}Query` — e.g., `GetProductDetailsQuery`
- [ ] Responses: `{Entity}Response` in `AspireApp.Shared`
- [ ] Blazor services: `{Feature}ApiService`
- [ ] Blazor pages: `{Feature}List.razor`, `{Feature}Detail.razor`

---

## 10. Test Quality

**Unit test rules:**

```csharp
// ❌ Testing implementation details
mockDb.Verify(d => d.SaveChangesAsync(...), Times.Once); // brittle

// ✅ Testing observable outcomes
result.Should().Be(expectedProductId);
result.Should().NotBeEmpty();

// ❌ No assertion
[Fact]
public async Task Handle_ReturnsWithoutException() { await handler.Handle(cmd, ct); }

// ✅ Assert the outcome
result.Should().BePositive();
_items.Should().HaveCount(3).And.AllSatisfy(p => p.Price.Should().BePositive());
```

**bUnit component test rules:**

```csharp
// ❌ Testing DOM specifics that can change
cut.Find(".mud-button-root.mud-button.mud-button-text");

// ✅ Testing semantic content
cut.Find("button[type=submit]").TextContent.Should().Contain("Save");
cut.Find("h1").TextContent.Should().Be("Products");
```

**Test naming:**
```
{MethodOrComponent}_When{Condition}_Should{ExpectedBehavior}

Examples:
Handle_WhenProductNameEmpty_ShouldThrowValidationException
Handle_WhenProductExists_ShouldReturnProductResponse
ProductCard_WhenDeleteClicked_ShouldInvokeOnDeleteCallback
```

---

## Anti-Patterns Summary

| Anti-Pattern | Why Tooling Misses It | How Skill Detects |
|---|---|---|
| AutoMapper | No analyzer configured | Scan for `mapper.Map<`, `.Adapt<` |
| EF entity in Shared | No project rule | Type has `[Key]`, `[Table]`, or `DbContext` reference |
| Read-after-write in command | Syntactically valid | DB query after `SaveChangesAsync` |
| Missing `[Authorize]` on Blazor page | No Blazor analyzer | @page without @attribute [Authorize] |
| HttpClient in Blazor component | No Blazor analyzer | `@inject HttpClient` in Components/ |
| Raw exception shown to user | No UI analyzer | `_error = ex.ToString()` or `ex.Message` in template |
| Validator-less command | No enforcement | Command record has no paired validator class |
| God handler | Line count may pass | Constructor has 4+ deps or description needs "and" |
