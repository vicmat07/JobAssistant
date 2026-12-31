# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Development Commands

* **Build solution:** `dotnet build`
* **Run API:** `dotnet run --project src/{ProjectName}.API`
* **Run all tests:** `dotnet test`
* **Run specific test project:** `dotnet test tests/{ProjectName}.Application.UnitTests`
* **Web app** (in `src/{ProjectName}.Web`): `npm start`, `npm run build`, `npm test -- --watch=false`, `npm run lint`
* **Format code:** `dotnet format`
* **Add EF Core migration:** `dotnet ef migrations add <MigrationName> --project src/{ProjectName}.Infrastructure --startup-project src/{ProjectName}.API`
* **Update database:** `dotnet ef database update --project src/{ProjectName}.Infrastructure --startup-project src/{ProjectName}.API`

## Package Management (Central Package Management)

This repository uses NuGet **Central Package Management (CPM)** via `Directory.Packages.props` at the solution root.

* **Adding packages:** Never include `Version="..."` attributes inside `.csproj` files. Add `<PackageVersion Include="..." Version="..." />` to `Directory.Packages.props` first, then add `<PackageReference Include="..." />` (without a version) to the target `.csproj`.
* **CLI shortcut:** Use `dotnet add src/{ProjectName}.Application package <PackageName>`—the .NET CLI automatically updates `Directory.Packages.props` and adds a versionless reference to the project.

## Architecture & Dependency Rules

The code is organized **by feature (vertical slices)** inside the Clean Architecture projects. A feature (`Profiles`, `ProfileImports`, `JobApplications`, `JobSearches`) has a folder with the same name in every project: `Features/<Feature>/`, or `<Feature>/` in Domain. Code only moves to a shared folder (`Common/`, `Persistence/`, `Llm/`, `Work/`) when it belongs to no feature. `Accounts` only exists in Infrastructure and API, because ASP.NET Core Identity provides its endpoints. Features depend on each other in one direction only: `JobSearches` -> `JobApplications` -> `Profiles` and `ProfileImports` -> `Profiles`.

This solution follows strict **Clean Architecture** principles. Dependencies point strictly inward: `API` -> `Infrastructure` -> `Application` -> `Domain`.

### 1. `src/{ProjectName}.Domain` (Core Business Logic)
* **Dependencies:** None (pure C#, no external NuGet packages).
* **Contains:** Entities, Value Objects, Domain Events, Enums, Domain Exceptions, Repository Interfaces.
* **Rules:**
  * Entities must encapsulate state; avoid public property setters (`private set;` or `init;`).
  * Enforce invariants inside entity constructors and domain methods.
  * Entities that belong to a user must inherit from `OwnedEntity`.
  * Never reference EF Core, ASP.NET, or serialization libraries here.

### 2. `src/{ProjectName}.Application` (Use Cases)
* **Dependencies:** `{ProjectName}.Domain` only.
* **Contains:** Use case handlers, DTOs, Validators (FluentValidation), Application Interfaces (e.g., `IApplicationDbContext`, `IEmailService`), Mapping profiles.
* **Rules:**
  * Give every use case its own folder with one handler (e.g., `Features/Profiles/Commands/CreateProfile/CreateProfileHandler.cs`) that has a single public `HandleAsync` method. Keep what only that use case needs in the same folder.
  * Register handlers and other services in the feature's `<Feature>Feature.cs`.
  * Every Command/Query must have a corresponding FluentValidation validator.
  * Do not return Domain Entities directly from handlers; always map to DTOs or Result objects.
  * Keep `ApplicationDbContext` thin: only the `DbSet`s that use cases need as an abstraction over the database. Persistence configuration and behaviour belong in `InfrastructureDbContext`.
  * Queries only return what belongs to the `CurrentUser`, and new entities are assigned to that user. Only background work may use `.IgnoreQueryFilters()`, to find its item; it must then call `currentUser.ActAs(item.OwnerId)`.
  * Never reference `{ProjectName}.Infrastructure` or `{ProjectName}.API`.

### 3. `src/{ProjectName}.Infrastructure` (External Concerns)
* **Dependencies:** `{ProjectName}.Application`, `{ProjectName}.Domain`.
* **Contains:** EF Core `DbContext`, Entity Type Configurations, Migrations, Repository implementations, External API clients, Identity/Auth services.
* **Rules:**
  * Put persistence configuration here whenever possible, not in `ApplicationDbContext`. `InfrastructureDbContext` applies it, including the filter by owner and the assignment of owners.
  * Keep `DbContext` configuration clean by using `IEntityTypeConfiguration<T>` classes in the folder of the feature they belong to (`Features/<Feature>/`).
  * Implement interfaces defined in `Application` and `Domain`.

### 4. `src/{ProjectName}.API` (Entry Point)
* **Dependencies:** `{ProjectName}.Application`, `{ProjectName}.Infrastructure` (for DI registration only).
* **Contains:** API Controllers, Middleware, Exception Handlers, Filters, `Program.cs`.
* **Rules:**
  * Inherit from a shared `ApiControllerBase` (decorated with `[ApiController]` and `[Route("api/[controller]")]`).
  * Keep controller actions thin—only bind request parameters, call the corresponding handler (injected into the action with `[FromServices]`), and return an `ActionResult<T>`.
  * Decorate endpoints with `[ProducesResponseType]` attributes for accurate OpenAPI/Swagger generation.
  * Never inject `DbContext` or repositories directly into controllers.

### 5. `src/{ProjectName}.Web` (Angular Front End)
* **Dependencies:** none on the .NET projects; it only uses the API over HTTP, always with relative `/api` addresses.
* **Contains:** `src/app/features/<feature>` with the same features as the .NET projects, `layout` and `shared`.
* **Rules:**
  * Use standalone components, signals, `httpResource` for loading and a service per feature for changes. Run changes through `injectAction()`, which reports errors to the user.
  * Use Angular Material for controls and Tailwind for layout. Take colours from the theme in `src/styles.css`, so that dark mode works.
  * The login is an HttpOnly cookie. Never store passwords or tokens in the browser.
  * When a DTO or enum of the API changes, update the feature's `*.models.ts`.

## Coding Conventions & Patterns

* **C# Style:** Use file-scoped namespaces, primary constructors for DI, and nullable reference types (`<Nullable>enable</Nullable>`).
* **Error Handling:** Use the **Result pattern** (e.g., `Result<T>`) for expected business/validation failures rather than throwing exceptions. Convert failed `Result` objects to RFC 7807 `ProblemDetails` in `ApiControllerBase`.
* **Logs:** Use message templates with named values. The dashboards in `observability` use the values `WorkType`, `Status`, `ModelTask`, `ModelResult`, `ErrorType`, `Seconds`, `InputTokens`, `OutputTokens` and `ContextPercent`, so update them when you rename one. Never log names, documents, prompts or other personal data.
* **AI telemetry:** Call the model only through `IStructuredLlmClient`, which reports every call. Name spans, metrics and attributes by the OpenTelemetry conventions for generative AI (`gen_ai.*`), or `jobassistant.*` when these have no name for it. Report checks of an answer with `logger.LogEvaluation()`.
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
