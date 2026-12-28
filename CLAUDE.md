# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Development Commands

* **Build solution:** `dotnet build`
* **Run API:** `dotnet run --project src/{ProjectName}.API`
* **Run all tests:** `dotnet test`
* **Run specific test project:** `dotnet test tests/{ProjectName}.Application.UnitTests`
* **Format code:** `dotnet format`
* **Add EF Core migration:** `dotnet ef migrations add <MigrationName> --project src/{ProjectName}.Infrastructure --startup-project src/{ProjectName}.API`
* **Update database:** `dotnet ef database update --project src/{ProjectName}.Infrastructure --startup-project src/{ProjectName}.API`

## Package Management (Central Package Management)

This repository uses NuGet **Central Package Management (CPM)** via `Directory.Packages.props` at the solution root.

* **Adding packages:** Never include `Version="..."` attributes inside `.csproj` files. Add `<PackageVersion Include="..." Version="..." />` to `Directory.Packages.props` first, then add `<PackageReference Include="..." />` (without a version) to the target `.csproj`.
* **CLI shortcut:** Use `dotnet add src/{ProjectName}.Application package <PackageName>`—the .NET CLI automatically updates `Directory.Packages.props` and adds a versionless reference to the project.

## Architecture & Dependency Rules

This solution follows strict **Clean Architecture** principles. Dependencies point strictly inward: `API` -> `Infrastructure` -> `Application` -> `Domain`.

### 1. `src/{ProjectName}.Domain` (Core Business Logic)
* **Dependencies:** None (pure C#, no external NuGet packages).
* **Contains:** Entities, Value Objects, Domain Events, Enums, Domain Exceptions, Repository Interfaces.
* **Rules:**
  * Entities must encapsulate state; avoid public property setters (`private set;` or `init;`).
  * Enforce invariants inside entity constructors and domain methods.
  * Never reference EF Core, ASP.NET, or serialization libraries here.

### 2. `src/{ProjectName}.Application` (Use Cases)
* **Dependencies:** `{ProjectName}.Domain` only.
* **Contains:** Application services, DTOs, Validators (FluentValidation), Application Interfaces (e.g., `IApplicationDbContext`, `IEmailService`), Mapping profiles.
* **Rules:**
  * Organize features vertically by domain concept (e.g., `Features/Orders/Commands/CreateOrder/`).
  * Every Command/Query must have a corresponding FluentValidation validator.
  * Do not return Domain Entities directly from handlers; always map to DTOs or Result objects.
  * Never reference `{ProjectName}.Infrastructure` or `{ProjectName}.API`.

### 3. `src/{ProjectName}.Infrastructure` (External Concerns)
* **Dependencies:** `{ProjectName}.Application`, `{ProjectName}.Domain`.
* **Contains:** EF Core `DbContext`, Entity Type Configurations, Migrations, Repository implementations, External API clients, Identity/Auth services.
* **Rules:**
  * Keep `DbContext` configuration clean by using `IEntityTypeConfiguration<T>` classes in a `Persistence/Configurations/` folder.
  * Implement interfaces defined in `Application` and `Domain`.

### 4. `src/{ProjectName}.API` (Entry Point)
* **Dependencies:** `{ProjectName}.Application`, `{ProjectName}.Infrastructure` (for DI registration only).
* **Contains:** API Controllers, Middleware, Exception Handlers, Filters, `Program.cs`.
* **Rules:**
  * Inherit from a shared `ApiControllerBase` (decorated with `[ApiController]` and `[Route("api/[controller]")]`).
  * Keep controller actions thin—only bind request parameters, call the corresponding service, and return an `ActionResult<T>`.
  * Decorate endpoints with `[ProducesResponseType]` attributes for accurate OpenAPI/Swagger generation.
  * Never inject `DbContext` or repositories directly into controllers.

## Coding Conventions & Patterns

* **C# Style:** Use file-scoped namespaces, primary constructors for DI, and nullable reference types (`<Nullable>enable</Nullable>`).
* **Error Handling:** Use the **Result pattern** (e.g., `Result<T>`) for expected business/validation failures rather than throwing exceptions. Convert failed `Result` objects to RFC 7807 `ProblemDetails` in `ApiControllerBase`.
* **Async/Await:** Always pass and propagate `CancellationToken` through all async controller actions, MediatR handlers, and EF Core queries.
* **EF Core Queries:** Always append `.AsNoTracking()` to read-only queries in Query handlers.

## Testing Guidelines

* **`tests/{ProjectName}.Domain.UnitTests`:** Test entity invariants, value object equality, and domain events.
* **`tests/{ProjectName}.Application.UnitTests`:** Test Command/Query handlers and validators using mocked interfaces (NSubstitute/Moq).
* **`tests/{ProjectName}.API.IntegrationTests`:** Test full HTTP controller pipelines using `WebApplicationFactory` and Testcontainers.

## Agent Workflow Instructions

* Before creating new files, check existing feature folders and controllers to match naming and structural conventions.
* Verify `Directory.Packages.props` whenever adding or upgrading NuGet dependencies so no stray `Version` attributes appear in `.csproj` files.
* Whenever you modify entities or EF Core configurations, remind the user if a new EF Core migration is required.
* Run `dotnet build` and `dotnet test` after making changes to verify compilation and ensure no architectural or logic regressions were introduced.
