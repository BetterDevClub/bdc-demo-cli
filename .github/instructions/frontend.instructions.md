---
applyTo: 'src/BDCDemo.Web/**'
---

# BDCDemo Frontend — Developer's Guide

Conventions and patterns for the **Blazor WebAssembly** frontend (`src/BDCDemo.Web/`).

## 1. Core Technologies

| Technology | Role |
|---|---|
| Blazor WebAssembly (.NET 10) | SPA frontend running in browser |
| Microsoft.Authentication.WebAssembly.Msal | Entra ID authentication via MSAL |
| HttpClient (typed services) | API communication |
| MudBlazor (or equivalent) | UI component library |
| Aspire ServiceDefaults | Service discovery for API URL |

## 2. Project Structure

```
src/BDCDemo.Web/
├── Pages/                     ← Routable pages (@page directive)
│   ├── Home.razor
│   ├── {Feature}/
│   │   ├── {Feature}List.razor
│   │   └── {Feature}Detail.razor
│   └── Auth/
│       └── Login.razor
├── Components/                ← Reusable, non-routable Razor components
│   ├── Layout/
│   │   ├── MainLayout.razor
│   │   └── NavMenu.razor
│   └── Shared/
│       ├── LoadingSpinner.razor
│       ├── ErrorMessage.razor
│       └── ConfirmDialog.razor
├── Services/                  ← Typed HttpClient API wrappers
│   └── {Feature}ApiService.cs
├── Auth/
│   └── CustomAuthorizationMessageHandler.cs
├── wwwroot/                   ← Static assets
│   ├── index.html
│   └── css/
└── Program.cs
```

## 3. Routable Pages

```razor
@* Pages/{Feature}/{Feature}List.razor *@
@page "/{feature}"
@using BDCDemo.Web.Services
@inject {Feature}ApiService ApiService
@inject NavigationManager Nav

<PageTitle>{Feature} List</PageTitle>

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
    <h1>{Feature}</h1>
    @foreach (var item in _items)
    {
        <div>@item.Name</div>
    }
}

@code {
    private List<{Entity}Response> _items = [];
    private bool _isLoading = true;
    private string? _error;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _items = await ApiService.GetAll{Entities}Async();
        }
        catch (Exception ex)
        {
            _error = ex.Message;
        }
        finally
        {
            _isLoading = false;
        }
    }
}
```

## 4. Typed API Services

```csharp
// Services/{Feature}ApiService.cs
namespace BDCDemo.Web.Services;

public sealed class {Feature}ApiService(HttpClient http)
{
    public async Task<List<{Entity}Response>> GetAll{Entities}Async(CancellationToken ct = default)
    {
        var response = await http.GetFromJsonAsync<List<{Entity}Response>>("/{feature}", ct);
        return response ?? [];
    }

    public async Task<{Entity}Response?> Get{Entity}Async(Guid id, CancellationToken ct = default)
        => await http.GetFromJsonAsync<{Entity}Response>($"/{feature}/{id}", ct);

    public async Task<Guid> Create{Entity}Async(Create{Entity}Request request, CancellationToken ct = default)
    {
        var response = await http.PostAsJsonAsync("/{feature}", request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(ct);
    }

    public async Task Update{Entity}Async(Guid id, Update{Entity}Request request, CancellationToken ct = default)
    {
        var response = await http.PutAsJsonAsync($"/{feature}/{id}", request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task Delete{Entity}Async(Guid id, CancellationToken ct = default)
    {
        var response = await http.DeleteAsync($"/{feature}/{id}", ct);
        response.EnsureSuccessStatusCode();
    }
}
```

## 5. Program.cs Bootstrap

```csharp
var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Aspire service discovery — resolves "apiservice" from Aspire env vars
builder.Services.AddHttpClient<{Feature}ApiService>(
    client => client.BaseAddress = new Uri(builder.Configuration["services__api__https__0"]
                                   ?? builder.Configuration["services__api__http__0"]
                                   ?? "https://localhost:7001"))
    .AddHttpMessageHandler<AuthorizationMessageHandler>();

// Entra ID auth via MSAL
builder.Services.AddMsalAuthentication(options =>
{
    builder.Configuration.Bind("AzureAd", options.ProviderOptions.Authentication);
    options.ProviderOptions.DefaultAccessTokenScopes.Add("api://{client-id}/access_as_user");
});

// Register all feature services
builder.Services.AddScoped<{Feature}ApiService>();

await builder.Build().RunAsync();
```

## 6. Authentication

Blazor WASM uses MSAL for Entra ID. Protect pages with `[Authorize]`:

```razor
@* In routable pages that require auth *@
@attribute [Authorize]
@using Microsoft.AspNetCore.Authorization

@* Redirect unauthenticated users *@
<AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)">
    <NotAuthorized>
        <RedirectToLogin />
    </NotAuthorized>
</AuthorizeRouteView>
```

Authorization message handler adds Bearer tokens to API calls:

```csharp
// Auth/CustomAuthorizationMessageHandler.cs
public sealed class CustomAuthorizationMessageHandler(
    IAccessTokenProvider provider, NavigationManager nav)
    : AuthorizationMessageHandler(provider, nav)
{
    public CustomAuthorizationMessageHandler()
    {
        // Configure the API base URL to attach tokens to
        ConfigureHandler(authorizedUrls: ["https://localhost:7001"]);
    }
}
```

## 7. Error Handling

- All API calls wrapped in `try/catch` in `OnInitializedAsync` and event handlers
- Show `<ErrorMessage>` component on failure — never expose raw exception messages to users
- Use `ILogger<T>` for logging exceptions (visible in Aspire dashboard locally)

```csharp
@inject ILogger<{ComponentName}> Logger

private async Task HandleSomeAction()
{
    try
    {
        await ApiService.DoSomethingAsync();
        Nav.NavigateTo("/success");
    }
    catch (HttpRequestException ex)
    {
        Logger.LogError(ex, "API call failed");
        _error = "An error occurred. Please try again.";
    }
}
```

## 8. Component Guidelines

- **Pages** (`Pages/`) are routable (`@page`), contain business logic coordination
- **Components** (`Components/`) are reusable, receive data via `[Parameter]`
- **No HttpClient in Components** — inject API services in Pages, pass data down as parameters
- Use `EventCallback<T>` for child → parent communication
- Prefer `@code {}` block over code-behind file for small components

### Component parameter pattern

```razor
@* Components/Shared/EntityCard.razor *@
<div class="card">
    <h3>@Item.Name</h3>
    <button @onclick="() => OnDelete.InvokeAsync(Item.Id)">Delete</button>
</div>

@code {
    [Parameter, EditorRequired] public {Entity}Response Item { get; set; } = default!;
    [Parameter] public EventCallback<Guid> OnDelete { get; set; }
}
```

## 9. Forms

Use `EditForm` with FluentValidation via `Blazored.FluentValidation` or built-in `DataAnnotationsValidator`:

```razor
<EditForm Model="_form" OnValidSubmit="HandleSubmit">
    <DataAnnotationsValidator />

    <div>
        <label>Name</label>
        <InputText @bind-Value="_form.Name" />
        <ValidationMessage For="@(() => _form.Name)" />
    </div>

    <button type="submit" disabled="@_isSubmitting">
        @(_isSubmitting ? "Saving..." : "Save")
    </button>
</EditForm>

@code {
    private Create{Entity}Request _form = new();
    private bool _isSubmitting;

    private async Task HandleSubmit()
    {
        _isSubmitting = true;
        try
        {
            var id = await ApiService.Create{Entity}Async(_form);
            Nav.NavigateTo($"/{feature}/{id}");
        }
        catch (HttpRequestException ex)
        {
            Logger.LogError(ex, "Submit failed");
            _error = "Failed to save. Please try again.";
        }
        finally
        {
            _isSubmitting = false;
        }
    }
}
```

## 10. State Management

- **Local component state** via `@code` fields — sufficient for most cases
- **Cross-component state** via scoped service with `StateHasChanged()` notification
- Avoid heavy client-side state libraries unless complexity demands it

## 11. Testing (Blazor)

Use **bUnit** for component tests:

```csharp
// tests/BDCDemo.Web.Tests/Components/EntityCardTests.cs
public class EntityCardTests : TestContext
{
    [Fact]
    public void EntityCard_WhenItemProvided_RendersName()
    {
        // Arrange
        var item = new {Entity}Response { Id = Guid.NewGuid(), Name = "Test Name" };

        // Act
        var cut = RenderComponent<EntityCard>(parameters => parameters
            .Add(p => p.Item, item));

        // Assert
        cut.Find("h3").TextContent.Should().Be("Test Name");
    }

    [Fact]
    public async Task EntityCard_WhenDeleteClicked_InvokesCallback()
    {
        // Arrange
        Guid? deletedId = null;
        var item = new {Entity}Response { Id = Guid.NewGuid(), Name = "Test" };
        var cut = RenderComponent<EntityCard>(parameters => parameters
            .Add(p => p.Item, item)
            .Add(p => p.OnDelete, EventCallback.Factory.Create<Guid>(this, id => deletedId = id)));

        // Act
        cut.Find("button").Click();

        // Assert
        deletedId.Should().Be(item.Id);
    }
}
```
