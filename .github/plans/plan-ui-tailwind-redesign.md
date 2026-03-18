# Plan: Tailwind CSS UI Redesign

## Metadata

**Type:** Refactor
**Layers Affected:** Web
**Created:** 2025-07-15
**Status:** Draft

## Goal

Replace the default/unstyled Blazor WASM UI with a polished Tailwind CSS design. This covers **only the UI layer** — no API, Shared DTO, or infrastructure changes. The Products + Categories CRUD features are assumed to already exist and function correctly. After this plan is applied, every page and layout component uses Tailwind utility classes with a consistent dark-sidebar + light-content design system.

## Research Findings

- Project namespace: `BDCDemo`, web project at `src/BDCDemo.Web/`
- Frontend conventions: `.github/instructions/frontend.instructions.md`
- Structure conventions: `.github/skills/project-structure/skill.md`
- Layout lives in `Components/Layout/` — `MainLayout.razor`, `NavMenu.razor`
- Shared components live in `Components/Shared/` — `LoadingSpinner.razor`, `ErrorMessage.razor`
- Pages follow `Pages/{Feature}/{Feature}List.razor`, `Pages/{Feature}/{Feature}Detail.razor`
- Create pages follow `Pages/{Feature}/Create{Feature}.razor`
- All pages use three-state rendering: `_isLoading` → `<LoadingSpinner />`, `_error` → `<ErrorMessage />`, else → content
- Forms use `EditForm` with `DataAnnotationsValidator`, `InputText`, `ValidationMessage`
- No build toolchain needed — Tailwind Play CDN via `<script>` tag is sufficient

## Design System

| Token | Value | Usage |
|---|---|---|
| Sidebar background | `bg-slate-900` | Main nav sidebar |
| Sidebar text | `text-slate-300` | Nav labels |
| Sidebar text hover | `text-white` | Active/hovered nav items |
| Sidebar accent | `bg-slate-800` | Hovered nav item background |
| Sidebar active | `bg-slate-800 text-white` | Current page nav item |
| Accent / primary | `indigo-600` | Buttons, links, active indicators |
| Page background | `bg-gray-50` | Main content area |
| Card background | `bg-white` | Cards, tables, form containers |
| Text primary | `text-gray-900` | Headings, table cell text |
| Text secondary | `text-gray-500` | Descriptions, empty states, labels |
| Border | `border-gray-200` | Table borders, card borders, dividers |
| Danger | `red-600` | Error messages, delete buttons |
| Success badge | `bg-green-100 text-green-800` | Status badges |

## Affected Files

### Modified Files

| File | Change |
|---|---|
| `src/BDCDemo.Web/wwwroot/index.html` | Add Tailwind CDN script, update `<html>`, `<body>`, `#app` classes |
| `src/BDCDemo.Web/Components/Layout/MainLayout.razor` | Two-column sidebar + content layout with Tailwind |
| `src/BDCDemo.Web/Components/Layout/NavMenu.razor` | Styled sidebar nav with SVG icons |
| `src/BDCDemo.Web/Components/Shared/LoadingSpinner.razor` | Tailwind-styled centered spinner |
| `src/BDCDemo.Web/Components/Shared/ErrorMessage.razor` | Tailwind-styled red alert box |
| `src/BDCDemo.Web/Pages/Products/ProductsList.razor` | Styled table layout with PageHeader |
| `src/BDCDemo.Web/Pages/Products/CreateProduct.razor` | Card-style form with Tailwind inputs |
| `src/BDCDemo.Web/Pages/Products/ProductDetail.razor` | Info card layout |
| `src/BDCDemo.Web/Pages/Categories/CategoriesList.razor` | Styled table layout with PageHeader |
| `src/BDCDemo.Web/Pages/Categories/CreateCategory.razor` | Card-style form with Tailwind inputs |
| `src/BDCDemo.Web/Pages/Categories/CategoryDetail.razor` | Info card layout |

### New Files

| File | Purpose |
|---|---|
| `src/BDCDemo.Web/Components/Shared/PageHeader.razor` | Reusable page title + action buttons slot |
| `src/BDCDemo.Web/Components/Shared/EmptyState.razor` | Empty table placeholder with icon |

---

## Implementation Steps

### Step 1: Tailwind CDN + index.html Setup

**File:** `src/BDCDemo.Web/wwwroot/index.html`

Replace the `<html>`, `<body>`, and `#app` div with the following structure. Keep all existing `<script>` tags (Blazor, MSAL, etc.) intact.

**Changes to make:**

1. Add `class="h-full"` to the `<html>` tag
2. Add `class="h-full bg-gray-50"` to the `<body>` tag
3. Add the Tailwind CDN `<script>` tag in `<head>` (before the closing `</head>`)
4. Change the `#app` div to `<div id="app" class="h-full">` — **no flex or centering classes on `#app` itself**
5. Wrap the loading indicator content (the text/spinner shown before Blazor loads) in an inner div that centers it

**Exact `<head>` addition** (place before `</head>`):

```html
<script src="https://cdn.tailwindcss.com"></script>
```

**Exact `#app` div replacement:**

```html
<div id="app" class="h-full">
    <div class="flex items-center justify-center h-full">
        <svg class="animate-spin h-8 w-8 text-indigo-600" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
            <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
            <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"></path>
        </svg>
    </div>
</div>
```

**Remove** any existing `app.css` or `<link>` to a custom stylesheet if it only contains default Blazor template styles. If there is a `css/app.css` link, keep it but ensure its contents don't conflict (clear out default Blazor styles like the sidebar CSS, `.valid.modified`, etc. — those will now be handled by Tailwind).

---

### Step 2: MainLayout.razor — Two-Column Layout

**File:** `src/BDCDemo.Web/Components/Layout/MainLayout.razor`

Replace the entire file content with:

```razor
@inherits LayoutComponentBase

<div class="flex h-full">
    <NavMenu />
    <main class="flex-1 w-full bg-gray-50 overflow-y-auto">
        <div class="py-8 px-6">
            @Body
        </div>
    </main>
</div>
```

**Key points:**
- Outer `div` is `flex h-full` — sidebar and content sit side by side, filling viewport height
- `<NavMenu />` renders the fixed-width sidebar (width defined in NavMenu itself)
- `<main>` uses `flex-1 w-full bg-gray-50 overflow-y-auto` — **never `max-w-*`** so content fills the viewport
- `py-8 px-6` provides comfortable padding inside the content area
- No `@using` changes needed — NavMenu is already in scope via `_Imports.razor`

---

### Step 3: NavMenu.razor — Styled Sidebar Navigation

**File:** `src/BDCDemo.Web/Components/Layout/NavMenu.razor`

Replace the entire file content with:

```razor
<nav class="flex flex-col w-64 min-h-full bg-slate-900">
    <!-- Logo / App name -->
    <div class="flex items-center h-16 px-6 border-b border-slate-700">
        <span class="text-xl font-bold text-white tracking-tight">BDCDemo</span>
    </div>

    <!-- Navigation links -->
    <ul class="flex flex-col flex-1 gap-1 px-3 py-4">
        <li>
            <NavLink href="/" class="flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-800 hover:text-white transition-colors" Match="NavLinkMatch.All" ActiveClass="bg-slate-800 text-white">
                <!-- Dashboard icon (Heroicons: home) -->
                <svg class="h-5 w-5 shrink-0" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M2.25 12l8.954-8.955a1.126 1.126 0 011.591 0L21.75 12M4.5 9.75v10.125c0 .621.504 1.125 1.125 1.125H9.75v-4.875c0-.621.504-1.125 1.125-1.125h2.25c.621 0 1.125.504 1.125 1.125V21h4.125c.621 0 1.125-.504 1.125-1.125V9.75M8.25 21h8.25" />
                </svg>
                Dashboard
            </NavLink>
        </li>
        <li>
            <NavLink href="/products" class="flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-800 hover:text-white transition-colors" ActiveClass="bg-slate-800 text-white">
                <!-- Products icon (Heroicons: cube) -->
                <svg class="h-5 w-5 shrink-0" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M21 7.5l-9-5.25L3 7.5m18 0l-9 5.25m9-5.25v9l-9 5.25M3 7.5l9 5.25M3 7.5v9l9 5.25m0-9v9" />
                </svg>
                Products
            </NavLink>
        </li>
        <li>
            <NavLink href="/categories" class="flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-800 hover:text-white transition-colors" ActiveClass="bg-slate-800 text-white">
                <!-- Categories icon (Heroicons: tag) -->
                <svg class="h-5 w-5 shrink-0" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M9.568 3H5.25A2.25 2.25 0 003 5.25v4.318c0 .597.237 1.17.659 1.591l9.581 9.581c.699.699 1.78.872 2.607.33a18.095 18.095 0 005.223-5.223c.542-.827.369-1.908-.33-2.607L11.16 3.66A2.25 2.25 0 009.568 3z" />
                    <path stroke-linecap="round" stroke-linejoin="round" d="M6 6h.008v.008H6V6z" />
                </svg>
                Categories
            </NavLink>
        </li>
    </ul>
</nav>
```

**Key points:**
- Sidebar is `w-64 min-h-full bg-slate-900` — fixed 16rem width, dark background
- Each `<NavLink>` uses Blazor's built-in `NavLink` component for active-page detection
- `ActiveClass="bg-slate-800 text-white"` highlights the current page
- Default (inactive) classes: `text-slate-300 hover:bg-slate-800 hover:text-white transition-colors`
- SVG icons are inline Heroicons (outline style), sized `h-5 w-5 shrink-0`
- No `@code` block needed — no toggle state; sidebar is always visible (desktop-first)

---

### Step 4: New Shared Component — PageHeader.razor

**File:** `src/BDCDemo.Web/Components/Shared/PageHeader.razor` *(new file)*

```razor
<div class="flex items-center justify-between mb-6">
    <div>
        <h1 class="text-2xl font-bold text-gray-900">@Title</h1>
        @if (Subtitle is not null)
        {
            <p class="mt-1 text-sm text-gray-500">@Subtitle</p>
        }
    </div>
    @if (Actions is not null)
    {
        <div class="flex items-center gap-3">
            @Actions
        </div>
    }
</div>

@code {
    [Parameter, EditorRequired] public string Title { get; set; } = default!;
    [Parameter] public string? Subtitle { get; set; }
    [Parameter] public RenderFragment? Actions { get; set; }
}
```

**Key points:**
- `flex items-center justify-between mb-6` — title on the left, action buttons on the right
- `Actions` is a `RenderFragment?` — callers place buttons inside `<Actions>` slot
- `Subtitle` is optional — shows descriptive text below the heading
- No API calls — pure presentation component receiving data via `[Parameter]`

---

### Step 5: New Shared Component — EmptyState.razor

**File:** `src/BDCDemo.Web/Components/Shared/EmptyState.razor` *(new file)*

```razor
<div class="text-center py-12">
    <!-- Empty state icon (Heroicons: inbox) -->
    <svg class="mx-auto h-12 w-12 text-gray-400" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="1.5" stroke="currentColor">
        <path stroke-linecap="round" stroke-linejoin="round" d="M2.25 13.5h3.86a2.25 2.25 0 012.012 1.244l.256.512a2.25 2.25 0 002.013 1.244h3.218a2.25 2.25 0 002.013-1.244l.256-.512a2.25 2.25 0 012.013-1.244h3.859M12 3v8.25m0 0l-3-3m3 3l3-3" />
    </svg>
    <h3 class="mt-2 text-sm font-semibold text-gray-900">@Title</h3>
    <p class="mt-1 text-sm text-gray-500">@Message</p>
</div>

@code {
    [Parameter, EditorRequired] public string Title { get; set; } = default!;
    [Parameter] public string Message { get; set; } = "Get started by creating a new item.";
}
```

---

### Step 6: Restyle LoadingSpinner.razor

**File:** `src/BDCDemo.Web/Components/Shared/LoadingSpinner.razor`

Replace the entire file content with:

```razor
<div class="flex items-center justify-center py-12">
    <svg class="animate-spin h-8 w-8 text-indigo-600" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
        <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
        <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z"></path>
    </svg>
</div>
```

**Key points:**
- `flex items-center justify-center py-12` — centered horizontally with vertical padding
- `animate-spin` — Tailwind's built-in spin animation
- `text-indigo-600` — accent color for the spinner
- SVG uses `currentColor` so the `text-indigo-600` class controls its color

---

### Step 7: Restyle ErrorMessage.razor

**File:** `src/BDCDemo.Web/Components/Shared/ErrorMessage.razor`

Replace the entire file content with:

```razor
<div class="rounded-md bg-red-50 border border-red-200 p-4">
    <div class="flex">
        <div class="shrink-0">
            <!-- Error icon (Heroicons: x-circle) -->
            <svg class="h-5 w-5 text-red-400" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20" fill="currentColor">
                <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zM8.28 7.22a.75.75 0 00-1.06 1.06L8.94 10l-1.72 1.72a.75.75 0 101.06 1.06L10 11.06l1.72 1.72a.75.75 0 101.06-1.06L11.06 10l1.72-1.72a.75.75 0 00-1.06-1.06L10 8.94 8.28 7.22z" clip-rule="evenodd" />
            </svg>
        </div>
        <div class="ml-3">
            <h3 class="text-sm font-medium text-red-800">Error</h3>
            <p class="mt-1 text-sm text-red-700">@Message</p>
        </div>
    </div>
</div>

@code {
    [Parameter, EditorRequired] public string Message { get; set; } = default!;
}
```

**Key points:**
- `bg-red-50 border border-red-200` — subtle red background with border
- Icon + text layout using `flex` with `shrink-0` on the icon
- `text-red-800` for heading, `text-red-700` for message body
- `[Parameter, EditorRequired]` per project conventions

---

### Step 8: ProductsList.razor — Styled Table Page

**File:** `src/BDCDemo.Web/Pages/Products/ProductsList.razor`

Restyle the template section only — **do not change `@code` block logic, `@inject` directives, `@page` directive, or `@attribute [Authorize]`**. Keep all existing state variables (`_items`, `_isLoading`, `_error`) and `OnInitializedAsync` intact.

Replace the **markup section** (everything between the directives and `@code {`) with:

```razor
<PageTitle>Products</PageTitle>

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
    <PageHeader Title="Products" Subtitle="Manage your product catalog">
        <Actions>
            <a href="/products/create" class="inline-flex items-center gap-2 rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 transition-colors">
                <svg class="h-4 w-4" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="2" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
                </svg>
                New Product
            </a>
        </Actions>
    </PageHeader>

    @if (_items.Count == 0)
    {
        <EmptyState Title="No products" Message="Get started by creating your first product." />
    }
    else
    {
        <div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden">
            <table class="min-w-full divide-y divide-gray-200">
                <thead class="bg-gray-50">
                    <tr>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Name</th>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Price</th>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Category</th>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Created</th>
                        <th scope="col" class="relative px-6 py-3"><span class="sr-only">View</span></th>
                    </tr>
                </thead>
                <tbody class="divide-y divide-gray-200 bg-white">
                    @foreach (var product in _items)
                    {
                        <tr class="hover:bg-gray-50 transition-colors">
                            <td class="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900">@product.Name</td>
                            <td class="px-6 py-4 whitespace-nowrap text-sm text-gray-500">@product.Price.ToString("C")</td>
                            <td class="px-6 py-4 whitespace-nowrap">
                                <span class="inline-flex items-center rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-800">
                                    @product.CategoryName
                                </span>
                            </td>
                            <td class="px-6 py-4 whitespace-nowrap text-sm text-gray-500">@product.CreatedAt.ToString("MMM dd, yyyy")</td>
                            <td class="px-6 py-4 whitespace-nowrap text-right text-sm">
                                <a href="@($"/products/{product.Id}")" class="text-indigo-600 hover:text-indigo-900 font-medium">View</a>
                            </td>
                        </tr>
                    }
                </tbody>
            </table>
        </div>
    }
}
```

**Key points:**
- `<PageHeader>` with `<Actions>` RenderFragment slot for the "New Product" button
- Button classes: `bg-indigo-600 hover:bg-indigo-500 text-white rounded-md px-4 py-2 text-sm font-semibold shadow-sm`
- Table wrapped in `bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden`
- Header row: `bg-gray-50` with `text-xs font-medium text-gray-500 uppercase tracking-wider`
- Body rows: `hover:bg-gray-50 transition-colors`
- Category badge: `bg-green-100 text-green-800 rounded-full px-2.5 py-0.5 text-xs font-medium`
- "View" link: `text-indigo-600 hover:text-indigo-900 font-medium`
- Empty state uses `<EmptyState>` component
- If the existing response DTO does not have `CategoryName`, adapt the badge to show whatever category field exists (e.g. `CategoryId`) — the implementer should check the actual `ProductResponse` record in `BDCDemo.Shared/Responses/`

---

### Step 9: CategoriesList.razor — Styled Table Page

**File:** `src/BDCDemo.Web/Pages/Categories/CategoriesList.razor`

Same approach as ProductsList — **do not change `@code` block logic**. Replace the markup section with:

```razor
<PageTitle>Categories</PageTitle>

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
    <PageHeader Title="Categories" Subtitle="Organize products into categories">
        <Actions>
            <a href="/categories/create" class="inline-flex items-center gap-2 rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 transition-colors">
                <svg class="h-4 w-4" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" stroke-width="2" stroke="currentColor">
                    <path stroke-linecap="round" stroke-linejoin="round" d="M12 4.5v15m7.5-7.5h-15" />
                </svg>
                New Category
            </a>
        </Actions>
    </PageHeader>

    @if (_items.Count == 0)
    {
        <EmptyState Title="No categories" Message="Get started by creating your first category." />
    }
    else
    {
        <div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden">
            <table class="min-w-full divide-y divide-gray-200">
                <thead class="bg-gray-50">
                    <tr>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Name</th>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Description</th>
                        <th scope="col" class="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">Created</th>
                        <th scope="col" class="relative px-6 py-3"><span class="sr-only">View</span></th>
                    </tr>
                </thead>
                <tbody class="divide-y divide-gray-200 bg-white">
                    @foreach (var category in _items)
                    {
                        <tr class="hover:bg-gray-50 transition-colors">
                            <td class="px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900">@category.Name</td>
                            <td class="px-6 py-4 text-sm text-gray-500 max-w-xs truncate">@category.Description</td>
                            <td class="px-6 py-4 whitespace-nowrap text-sm text-gray-500">@category.CreatedAt.ToString("MMM dd, yyyy")</td>
                            <td class="px-6 py-4 whitespace-nowrap text-right text-sm">
                                <a href="@($"/categories/{category.Id}")" class="text-indigo-600 hover:text-indigo-900 font-medium">View</a>
                            </td>
                        </tr>
                    }
                </tbody>
            </table>
        </div>
    }
}
```

**Key points:**
- Identical table styling pattern as ProductsList for consistency
- Description column uses `max-w-xs truncate` to prevent very long descriptions from breaking layout
- Columns adapted for category fields: Name, Description, Created
- Implementer should verify actual field names in `CategoryResponse` record

---

### Step 10: CreateProduct.razor — Card-Style Form

**File:** `src/BDCDemo.Web/Pages/Products/CreateProduct.razor`

Replace the markup section only. **Keep `@code` block, `@inject`, `@page`, `@attribute [Authorize]` unchanged.**

```razor
<PageTitle>Create Product</PageTitle>

<PageHeader Title="Create Product" Subtitle="Add a new product to the catalog" />

<div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg">
    <EditForm Model="_form" OnValidSubmit="HandleSubmit" class="p-6">
        <DataAnnotationsValidator />

        @if (_error is not null)
        {
            <div class="mb-6">
                <ErrorMessage Message="@_error" />
            </div>
        }

        <div class="space-y-6">
            <!-- Name field -->
            <div>
                <label for="name" class="block text-sm font-medium text-gray-700">Name</label>
                <InputText id="name" @bind-Value="_form.Name" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm" placeholder="Enter product name" />
                <ValidationMessage For="@(() => _form.Name)" class="mt-1 text-sm text-red-600" />
            </div>

            <!-- Price field -->
            <div>
                <label for="price" class="block text-sm font-medium text-gray-700">Price</label>
                <InputNumber id="price" @bind-Value="_form.Price" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm" placeholder="0.00" />
                <ValidationMessage For="@(() => _form.Price)" class="mt-1 text-sm text-red-600" />
            </div>

            <!-- Category field -->
            <div>
                <label for="category" class="block text-sm font-medium text-gray-700">Category</label>
                <InputSelect id="category" @bind-Value="_form.CategoryId" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm">
                    <option value="">Select a category</option>
                    @if (_categories is not null)
                    {
                        @foreach (var cat in _categories)
                        {
                            <option value="@cat.Id">@cat.Name</option>
                        }
                    }
                </InputSelect>
                <ValidationMessage For="@(() => _form.CategoryId)" class="mt-1 text-sm text-red-600" />
            </div>

            <!-- Description field (if applicable) -->
            <div>
                <label for="description" class="block text-sm font-medium text-gray-700">Description</label>
                <InputTextArea id="description" @bind-Value="_form.Description" rows="3" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm" placeholder="Optional description" />
                <ValidationMessage For="@(() => _form.Description)" class="mt-1 text-sm text-red-600" />
            </div>
        </div>

        <!-- Action buttons -->
        <div class="mt-8 flex items-center justify-end gap-3 border-t border-gray-200 pt-6">
            <a href="/products" class="rounded-md bg-white px-4 py-2 text-sm font-semibold text-gray-900 shadow-sm ring-1 ring-inset ring-gray-300 hover:bg-gray-50 transition-colors">Cancel</a>
            <button type="submit" disabled="@_isSubmitting" class="rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 transition-colors disabled:opacity-50 disabled:cursor-not-allowed">
                @(_isSubmitting ? "Saving..." : "Create Product")
            </button>
        </div>
    </EditForm>
</div>
```

**Key points:**
- Card wrapper: `bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg`
- Form inside card with `p-6` padding
- Each field: `<label>` + `<Input*>` + `<ValidationMessage>` in a `<div>`
- Input classes: `block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm`
- Validation message: `text-sm text-red-600`
- Submit button: `bg-indigo-600` with `disabled:opacity-50 disabled:cursor-not-allowed`
- Cancel button: `bg-white ring-1 ring-inset ring-gray-300 hover:bg-gray-50`
- **Implementer note:** Adapt fields to match the actual `CreateProductRequest` DTO. If there is no `Description` or `CategoryId` field, remove those form fields. If additional fields exist, add them using the same pattern.

---

### Step 11: CreateCategory.razor — Card-Style Form

**File:** `src/BDCDemo.Web/Pages/Categories/CreateCategory.razor`

Same card-form pattern. Replace markup section only:

```razor
<PageTitle>Create Category</PageTitle>

<PageHeader Title="Create Category" Subtitle="Add a new product category" />

<div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg">
    <EditForm Model="_form" OnValidSubmit="HandleSubmit" class="p-6">
        <DataAnnotationsValidator />

        @if (_error is not null)
        {
            <div class="mb-6">
                <ErrorMessage Message="@_error" />
            </div>
        }

        <div class="space-y-6">
            <!-- Name field -->
            <div>
                <label for="name" class="block text-sm font-medium text-gray-700">Name</label>
                <InputText id="name" @bind-Value="_form.Name" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm" placeholder="Enter category name" />
                <ValidationMessage For="@(() => _form.Name)" class="mt-1 text-sm text-red-600" />
            </div>

            <!-- Description field -->
            <div>
                <label for="description" class="block text-sm font-medium text-gray-700">Description</label>
                <InputTextArea id="description" @bind-Value="_form.Description" rows="3" class="mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm" placeholder="Optional description" />
                <ValidationMessage For="@(() => _form.Description)" class="mt-1 text-sm text-red-600" />
            </div>
        </div>

        <!-- Action buttons -->
        <div class="mt-8 flex items-center justify-end gap-3 border-t border-gray-200 pt-6">
            <a href="/categories" class="rounded-md bg-white px-4 py-2 text-sm font-semibold text-gray-900 shadow-sm ring-1 ring-inset ring-gray-300 hover:bg-gray-50 transition-colors">Cancel</a>
            <button type="submit" disabled="@_isSubmitting" class="rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 transition-colors disabled:opacity-50 disabled:cursor-not-allowed">
                @(_isSubmitting ? "Saving..." : "Create Category")
            </button>
        </div>
    </EditForm>
</div>
```

**Implementer note:** Adapt fields to match the actual `CreateCategoryRequest` DTO.

---

### Step 12: ProductDetail.razor — Info Card Layout

**File:** `src/BDCDemo.Web/Pages/Products/ProductDetail.razor`

Replace markup section only. **Keep `@code` block unchanged.**

```razor
<PageTitle>Product Detail</PageTitle>

@if (_isLoading)
{
    <LoadingSpinner />
}
else if (_error is not null)
{
    <ErrorMessage Message="@_error" />
}
else if (_product is not null)
{
    <PageHeader Title="@_product.Name">
        <Actions>
            <a href="/products" class="rounded-md bg-white px-4 py-2 text-sm font-semibold text-gray-900 shadow-sm ring-1 ring-inset ring-gray-300 hover:bg-gray-50 transition-colors">Back to Products</a>
        </Actions>
    </PageHeader>

    <div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden">
        <div class="border-b border-gray-200 bg-gray-50 px-6 py-4">
            <h2 class="text-base font-semibold text-gray-900">Product Information</h2>
        </div>
        <dl class="divide-y divide-gray-200">
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Name</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@_product.Name</dd>
            </div>
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Price</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@_product.Price.ToString("C")</dd>
            </div>
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Category</dt>
                <dd class="mt-1 sm:col-span-2 sm:mt-0">
                    <span class="inline-flex items-center rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-800">@_product.CategoryName</span>
                </dd>
            </div>
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Created</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@_product.CreatedAt.ToString("MMMM dd, yyyy 'at' h:mm tt")</dd>
            </div>
        </dl>
    </div>
}
```

**Key points:**
- Description list (`<dl>`) with `sm:grid sm:grid-cols-3 sm:gap-4` for responsive label/value layout
- Card header with `bg-gray-50` section title
- Category shown as a green badge (same style as list pages)
- "Back to Products" button in PageHeader Actions
- **Implementer note:** Adapt `<dl>` rows to match actual `ProductResponse` fields. If there's a `Description` field, add another row for it.

---

### Step 13: CategoryDetail.razor — Info Card Layout

**File:** `src/BDCDemo.Web/Pages/Categories/CategoryDetail.razor`

Replace markup section only:

```razor
<PageTitle>Category Detail</PageTitle>

@if (_isLoading)
{
    <LoadingSpinner />
}
else if (_error is not null)
{
    <ErrorMessage Message="@_error" />
}
else if (_category is not null)
{
    <PageHeader Title="@_category.Name">
        <Actions>
            <a href="/categories" class="rounded-md bg-white px-4 py-2 text-sm font-semibold text-gray-900 shadow-sm ring-1 ring-inset ring-gray-300 hover:bg-gray-50 transition-colors">Back to Categories</a>
        </Actions>
    </PageHeader>

    <div class="bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden">
        <div class="border-b border-gray-200 bg-gray-50 px-6 py-4">
            <h2 class="text-base font-semibold text-gray-900">Category Information</h2>
        </div>
        <dl class="divide-y divide-gray-200">
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Name</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@_category.Name</dd>
            </div>
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Description</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@(_category.Description ?? "—")</dd>
            </div>
            <div class="px-6 py-4 sm:grid sm:grid-cols-3 sm:gap-4">
                <dt class="text-sm font-medium text-gray-500">Created</dt>
                <dd class="mt-1 text-sm text-gray-900 sm:col-span-2 sm:mt-0">@_category.CreatedAt.ToString("MMMM dd, yyyy 'at' h:mm tt")</dd>
            </div>
        </dl>
    </div>
}
```

**Implementer note:** Adapt rows to match actual `CategoryResponse` fields.

---

### Step 14: Clean Up Legacy CSS (if applicable)

**File:** `src/BDCDemo.Web/wwwroot/css/app.css` (if it exists)

- Remove all default Blazor template styles (`.sidebar`, `.top-row`, `.content`, `#blazor-error-ui`, `.valid.modified`, `.invalid`, etc.)
- Keep only CSS that Tailwind cannot handle (e.g. `@font-face` declarations, CSS custom properties for MSAL, print styles)
- If the file becomes empty or near-empty, it can be deleted and its `<link>` removed from `index.html`

### Final Step: Validation

After all changes are applied:

```bash
# Build the full solution
dotnet build BDC-demo-cli-4.sln

# Run Blazor component tests
dotnet test tests/BDCDemo.Web.Tests/

# Start the Aspire AppHost and visually verify
dotnet run --project src/BDCDemo.AppHost
```

**Visual checks (manual):**
- [ ] Sidebar is dark (`slate-900`), 16rem wide, full height
- [ ] Content area fills remaining viewport width — no max-width constraint
- [ ] Nav links highlight correctly on active page
- [ ] Products list table renders with hover effect on rows
- [ ] Categories list table renders with hover effect on rows
- [ ] "New Product" / "New Category" buttons are indigo and positioned in the page header
- [ ] Create forms render inside white cards with proper field spacing
- [ ] Detail pages show description-list layout with gray-50 header
- [ ] Loading spinner shows centered indigo animation
- [ ] Error message shows red alert box
- [ ] Empty state shows inbox icon and message when lists are empty
- [ ] No horizontal scroll on any page
- [ ] Initial app load (before Blazor boots) shows centered spinner

---

## Tailwind Class Reference (Quick Lookup for Implementer)

### Reusable Class Groups

| Element | Exact Classes |
|---|---|
| **Primary button** | `rounded-md bg-indigo-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-indigo-500 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 transition-colors` |
| **Secondary button** | `rounded-md bg-white px-4 py-2 text-sm font-semibold text-gray-900 shadow-sm ring-1 ring-inset ring-gray-300 hover:bg-gray-50 transition-colors` |
| **Disabled state** (add to button) | `disabled:opacity-50 disabled:cursor-not-allowed` |
| **Card container** | `bg-white shadow-sm ring-1 ring-gray-900/5 rounded-lg overflow-hidden` |
| **Card section header** | `border-b border-gray-200 bg-gray-50 px-6 py-4` |
| **Table header cell** | `px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider` |
| **Table body cell** | `px-6 py-4 whitespace-nowrap text-sm text-gray-500` |
| **Table body cell (primary)** | `px-6 py-4 whitespace-nowrap text-sm font-medium text-gray-900` |
| **Table row hover** | `hover:bg-gray-50 transition-colors` |
| **Badge (green)** | `inline-flex items-center rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-800` |
| **Form input** | `mt-1 block w-full rounded-md border border-gray-300 px-3 py-2 text-gray-900 shadow-sm placeholder:text-gray-400 focus:border-indigo-500 focus:ring-1 focus:ring-indigo-500 sm:text-sm` |
| **Form label** | `block text-sm font-medium text-gray-700` |
| **Validation error text** | `mt-1 text-sm text-red-600` |
| **Link (in table)** | `text-indigo-600 hover:text-indigo-900 font-medium` |
| **Nav item (inactive)** | `flex items-center gap-3 rounded-md px-3 py-2 text-sm font-medium text-slate-300 hover:bg-slate-800 hover:text-white transition-colors` |
| **Nav item (active)** | `bg-slate-800 text-white` (via `ActiveClass`) |

---

## Acceptance Criteria

- [ ] Tailwind CDN script present in `index.html` `<head>`
- [ ] `<html class="h-full">`, `<body class="h-full bg-gray-50">`, `<div id="app" class="h-full">`
- [ ] `MainLayout.razor` renders two-column flex layout (sidebar + `flex-1 w-full` content)
- [ ] **No `max-w-*` class** on the content area — content fills available width
- [ ] `NavMenu.razor` has dark sidebar with SVG icons for Dashboard, Products, Categories
- [ ] Active nav item highlighted with `bg-slate-800 text-white`
- [ ] `PageHeader.razor` component created with `Title`, `Subtitle`, and `Actions` RenderFragment
- [ ] `EmptyState.razor` component created with inbox icon
- [ ] `LoadingSpinner.razor` shows centered indigo animated spinner
- [ ] `ErrorMessage.razor` shows red alert box with icon
- [ ] `ProductsList.razor` uses styled table with header, hover rows, green badges, PageHeader with "New Product" button
- [ ] `CategoriesList.razor` uses styled table with PageHeader and "New Category" button
- [ ] `CreateProduct.razor` renders card-style form with labeled inputs and cancel/submit buttons
- [ ] `CreateCategory.razor` renders card-style form with labeled inputs and cancel/submit buttons
- [ ] `ProductDetail.razor` renders info card with description-list layout
- [ ] `CategoryDetail.razor` renders info card with description-list layout
- [ ] No `@code` block logic was changed — only markup/template sections were modified
- [ ] All pages still have `@attribute [Authorize]` (not removed during redesign)
- [ ] Three-state rendering (loading/error/success) preserved on all pages
- [ ] Build succeeds with 0 errors
- [ ] Existing bUnit tests still pass (or are updated only for changed markup selectors)
