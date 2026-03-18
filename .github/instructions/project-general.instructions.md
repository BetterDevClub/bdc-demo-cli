---
applyTo: '**'
---

# BDCDemo — General Project Instructions

High-level overview and cross-cutting conventions for all developers and AI agents.

## 1. Project Purpose

**BDCDemo** is a cloud-native web application. It consists of:
- A **.NET Aspire**-orchestrated backend API (ASP.NET Core Minimal API)
- A **Blazor WebAssembly** frontend served via Azure Static Web Apps
- Relational data in **Azure SQL Database** via EF Core
- Observability through **Azure Application Insights**

## 2. Core Architecture Decisions

- **Vertical slice architecture** on the API — each feature owns its endpoints, commands, queries, and validators
- **Shared contracts** (`BDCDemo.Shared`) for request/response DTOs shared between API and Blazor WASM
- **CQRS with MediatR** — commands mutate state, queries read state; no mixing
- **EF Core migrations** managed in `src/BDCDemo.Api/Data/Migrations/`
- **Azure Developer CLI (`azd`)** for infrastructure provisioning and deployment

## 3. How to Approach a New Feature

1. **Load relevant instructions** — `backend.instructions.md` for API, `frontend.instructions.md` for Blazor
2. **Use the `planner` agent** to research existing patterns and produce a plan file in `.github/plans/`
3. **Use the `implementer` agent** to execute the plan step by step
4. **Use the `verifier` agent** to confirm build and tests pass
5. **Use the `code-reviewer` agent** before merging to generate a review report

## 4. Key Folder Locations

| What | Where |
|---|---|
| API feature code | `src/BDCDemo.Api/Features/{Feature}/` |
| Blazor pages | `src/BDCDemo.Web/Pages/` |
| Blazor components | `src/BDCDemo.Web/Components/` |
| Blazor API services | `src/BDCDemo.Web/Services/` |
| Shared DTOs | `src/BDCDemo.Shared/` |
| EF migrations | `src/BDCDemo.Api/Data/Migrations/` |
| Aspire AppHost | `src/BDCDemo.AppHost/Program.cs` |
| Azure infrastructure | `infrastructure/` |
| Plan files | `.github/plans/` |

## 5. Environment Configuration

- Local development uses `.NET Aspire` — run `dotnet run --project src/BDCDemo.AppHost`
- Secrets managed via `dotnet user-secrets` locally, Azure Key Vault in production
- `appsettings.json` — base configuration (non-secret)
- `appsettings.Development.json` — local overrides (not in source control)
- Environment variables override `appsettings` in all deployed environments

## 6. Cross-Cutting Concerns

### Authentication
- **Entra ID (Azure AD)** via `Microsoft.Identity.Web` on the API
- Blazor WASM uses **MSAL.js** via `Microsoft.Authentication.WebAssembly.Msal`
- All API endpoints require authorization by default — opt out explicitly only where needed

### Logging & Observability
- **Serilog** on the API, configured through Aspire's `ServiceDefaults`
- All telemetry flows to **Azure Application Insights** in production
- Use `ILogger<T>` — never `Console.WriteLine` in production code

### Error Handling
- API returns RFC 9457 Problem Details on errors (built-in via `AddProblemDetails()`)
- Validation errors return `400 Bad Request` with FluentValidation details
- Unhandled exceptions return `500 Internal Server Error` without leaking stack traces

## 7. Code Style

- C# 13 features where appropriate; always file-scoped namespaces
- `record` types for DTOs, commands, queries (immutable, value-based)
- Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- `.editorconfig` at solution root enforces formatting
- Run `dotnet format` before committing

## 8. Testing Strategy

| Type | Project | Framework |
|---|---|---|
| API unit tests | `BDCDemo.Api.Tests` | xUnit + FluentAssertions + NSubstitute |
| Blazor component tests | `BDCDemo.Web.Tests` | xUnit + bUnit + FluentAssertions |
| Integration tests | `BDCDemo.Integration.Tests` | xUnit + Aspire testing host |

- Every new handler must have a corresponding unit test class
- Use `// Arrange / // Act / // Assert` structure consistently
- Test naming: `{Method}_When{Condition}_Should{ExpectedBehavior}`
