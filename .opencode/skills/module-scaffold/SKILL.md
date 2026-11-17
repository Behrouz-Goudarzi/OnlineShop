---
name: module-scaffold
description: Create or extend a module/service project and wire its endpoints into the API host, treating the module and its API surface as one area. Use when a request names a service/module project or asks to expose a service's endpoints.
---

# Module scaffold

## When to use

- A request names a module/service to create or to extend as a whole: `Services/{ModuleName}/{ModuleName}`.
- A request asks for a service's endpoints to be exposed, or asks for an API project for that service.
- The module exists but its registration, endpoints or project wiring are missing.

A request that only adds a command or query to an existing module belongs to `feature-slice`, not here.

## Refuse when

- `module-structure-validation` returned `BLOCKED` for the target module. Do not scaffold on a broken base.
- The requested capability needs a provider call but no contract exists yet. Run `feature-slice` (contract only) or `external-provider-acl` (contract confirmed) first.
- The request would add a `ProjectReference` between two modules. Module-to-module access goes through `Shared/Shared/Contracts` or a primitive identifier.
- The request would duplicate an existing module under a second name.

## Procedure

1. Read the target module (or the closest sibling), `AGENTS.md`, and `.opencode/context/PROJECT.md`. Locate `Presentations/Api/Registration.cs` and the host's module calls.
2. Create `Services/{ModuleName}/{ModuleName}/{ModuleName}.csproj` targeting the repository's framework, referencing `Shared/Shared` only. Do not reference another module.
3. Create `Registration.cs` with the module's three public entry points, matching sibling modules:
   - `Add{ModuleName}Persistence(this IServiceCollection services, IConfiguration configuration)`
   - `Add{ModuleName}Features(this IServiceCollection services)`
   - `Map{ModuleName}Endpoints(this IEndpointRouteBuilder endpoints)`
   The module-local context interface (`I{ModuleName}DbContext`) and the DbContext belong to `ef-dbcontext-configuration`.
4. Create only the folders the work needs, in the repository layout:
   `Domain/{AggregateRootName}s/`, `Features/{Area}/Commands|Queries/`, `Persistence/Configurations/{AggregateRootName}s/`, `Contracts/`, `Infrastructures/ACLs/`.
5. Wire the module into the host exactly once: register persistence with the module's connection string, call the feature registration, and map the endpoints. Keep the host thin; it holds composition, not behavior.
6. When a dedicated API project is requested for the service, create it empty and map that service's endpoints there, so the module and its API surface remain one area. Do not copy domain or feature code into the API project.
7. Keep every implementation type `internal`; only `Registration.cs` and `Contracts/` cross the assembly boundary.
8. Do not add MediatR, a mediator clone, a generic repository, or speculative layers for empty folders.

## Verify

- The project builds and the host still starts.
- Each endpoint is mapped once: `grep` the route prefix across the module and the host.
- `dotnet build` succeeds for the module and `Presentations/Api`.
- Report the created paths, the registration points, and anything not verified.

## Bounded scan

Read only: `Services/{ModuleName}/`, `Services/{sibling}/Registration.cs`, `Presentations/Api/Registration.cs`, `Shared/Shared/*.csproj`, `AGENTS.md`, `.opencode/context/PROJECT.md`, and the documentation indexes those point to (`docs/README.md` → `docs/business/README.md` or `docs/tech/README.md` → module index → feature index). Do not browse unrelated modules, `docs/` trees, or `Tests/` beyond the one relevant project. When the request says `refactor`, scan only the area it names.
