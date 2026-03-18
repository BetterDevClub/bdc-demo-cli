# GitHub Copilot Instructions — BDC-Demo-CLI

Comprehensive guide for GitHub Copilot to understand the BDC-Demo-CLI project's architecture, conventions, and development workflows.

## 1. Project Overview

**BDC-Demo-CLI** (namespace: `BDCDemo`) is a cloud-native web application built with **.NET Aspire** for orchestration, an **ASP.NET Core Minimal API** backend, and a **Blazor WebAssembly** frontend. All Azure infrastructure is declared as code and deployed via the Azure Developer CLI (`azd`).

## 2. High-Level Architecture

```
┌──────────────────────────────────────────────────────┐
│                   .NET Aspire AppHost                │
│          (local orchestration + service discovery)   │
├────────────────────┬─────────────────────────────────┤
│  BDCDemo.Api       │  BDCDemo.Web                    │
│  (Minimal API)     │  (Blazor WebAssembly)           │
│  ASP.NET Core      │  Hosted on Azure Static         │
│  Azure App Service │  Web Apps                       │
├────────────────────┴─────────────────────────────────┤
│  BDCDemo.Shared — Shared DTOs & Contracts             │
├──────────────────────────────────────────────────────┤
│  Azure SQL Database (EF Core)                        │
│  Azure Application Insights (telemetry)              │
│  Azure Key Vault (secrets)                           │
└──────────────────────────────────────────────────────┘
```

## 3. Solution Layout

```
BDC-Demo-CLI.sln
├── src/
│   ├── BDCDemo.AppHost/             ← .NET Aspire orchestration (entry point for dev)
│   ├── BDCDemo.ServiceDefaults/     ← Shared Aspire service defaults (OTEL, health checks)
│   ├── BDCDemo.Api/                 ← ASP.NET Core Minimal API backend
│   │   ├── Features/                ← Vertical slice feature folders
│   │   │   └── {Feature}/
│   │   │       ├── {Feature}Endpoints.cs
│   │   │       ├── Commands/
│   │   │       ├── Queries/
│   │   │       └── Validators/
│   │   ├── Data/                    ← EF Core DbContext + migrations
│   │   ├── Middleware/
│   │   └── Program.cs
│   ├── BDCDemo.Web/                 ← Blazor WebAssembly frontend
│   │   ├── Pages/                   ← Routable pages (@page)
│   │   ├── Components/              ← Reusable Razor components
│   │   ├── Services/                ← Typed HttpClient service wrappers
│   │   └── Program.cs
│   └── BDCDemo.Shared/              ← Shared request/response DTOs
│       ├── Requests/
│       └── Responses/
├── tests/
│   ├── BDCDemo.Api.Tests/           ← API unit tests (xUnit + NSubstitute)
│   ├── BDCDemo.Web.Tests/           ← Blazor component tests (bUnit)
│   └── BDCDemo.Integration.Tests/   ← Aspire integration tests
└── infrastructure/                  ← Azure Bicep + azd configuration
    ├── main.bicep
    ├── main.parameters.json
    └── azure.yaml                   ← Azure Developer CLI manifest
```

## 4. Technology Stack

| Layer | Technology |
|---|---|
| Orchestration | .NET Aspire 10 |
| Backend | ASP.NET Core Minimal API (.NET 10) |
| Frontend | Blazor WebAssembly (.NET 10) |
| ORM | Entity Framework Core 10 |
| Validation | FluentValidation |
| Mediator | MediatR |
| Auth | Microsoft.Identity.Web (Entra ID) |
| Testing | xUnit + FluentAssertions + bUnit |
| IaC | Azure Bicep + Azure Developer CLI (azd) |
| CI/CD | GitHub Actions |

## 5. Azure Services

| Service | Purpose |
|---|---|
| Azure App Service | Hosts the ASP.NET Core Minimal API |
| Azure Static Web Apps | Hosts the Blazor WebAssembly frontend |
| Azure Application Insights | Distributed tracing, logging, metrics |
| Azure SQL Server + Database | Relational data store |
| Azure Key Vault | Secrets management |
| Azure Container Registry | (optional) Container image storage |

## 6. Development Guides

- **Backend**: `.github/instructions/backend.instructions.md`
- **Frontend**: `.github/instructions/frontend.instructions.md`
- **Azure/Deployment**: `.github/instructions/azure.instructions.md`
- **General**: `.github/instructions/project-general.instructions.md`

## 7. Agents

| Agent | Purpose | Model |
|---|---|---|
| `planner` | Research codebase, create plan files | Opus |
| `implementer` | Execute plan files, write code | Sonnet |
| `code-reviewer` | Review changes, generate review report | Opus |
| `verifier` | Run build + tests, auto-fix errors | Sonnet |
| `azure-deploy` | Deploy to Azure, validate infrastructure | Sonnet |

## 8. Skills

| Skill | Purpose |
|---|---|
| `aspire` | .NET Aspire AppHost, integrations, deployment |
| `appinsights-instrumentation` | Azure Application Insights setup |
| `azure-static-web-apps` | Blazor WASM on Azure Static Web Apps |
| `project-structure` | Folder conventions, naming rules |
| `code-quality-rules` | CQRS integrity, Blazor patterns, quality gates |

## 9. General Rules

- **Always read** the relevant `*.instructions.md` before making changes
- **Follow existing patterns** — find a similar file before creating a new one
- **Vertical slices** — each feature is self-contained in its `Features/{Feature}/` folder
- **Shared contracts** in `BDCDemo.Shared` — no business logic, no EF entities
- **No secrets in code** — use Azure Key Vault references and `appsettings.*.json`
- **Significant changes** — ask whether to update `.github/copilot-instructions.md` or instruction files
