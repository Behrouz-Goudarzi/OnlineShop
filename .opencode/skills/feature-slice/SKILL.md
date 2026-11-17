---
name: feature-slice
description: Implement one command or query vertical slice inside an existing module, including request, handler, endpoint and validator, and create only a provider contract when an external dependency is needed. Use for feature work in a module.
---

# Feature slice

## When to use

- One operation is requested in an existing module: create, update, change state, or read a projection.
- A request names a `Features/...` capability, a route, or a use case inside a module.

Whole-module creation belongs to `module-scaffold`; provider implementation belongs to
`external-provider-acl`; mapping changes belong to `ef-dbcontext-configuration`.

## Refuse when

- `module-structure-validation` returned `BLOCKED` for the module.
- The feature needs a provider call whose contract is not yet defined, and the request asks for the
  provider implementation. Create or confirm the contract first, then hand off.
- The request would place business invariants in the endpoint or validator instead of the aggregate.
- The request would add MediatR, `IRequest`, a pipeline behavior, or a mediator substitute.

## Procedure

1. Read the module's `Registration.cs`, one sibling command slice and one sibling query slice, the
   target aggregate, and its EF configuration.
2. Choose the folder convention of the target module:
   - Existing module: `Features/{Area}/Commands/{FeatureName}/` and `Features/{Area}/Queries/{FeatureName}/`.
   - New module following the target tree: `Features/Commands/{FeatureName}/` and `Features/Queries/{FeatureName}/`.
   Preserve the existing layout until a request explicitly asks to refactor it.
3. Create the slice files with the module's naming: `{FeatureName}Request.cs`, `{FeatureName}Handler.cs`,
   `{FeatureName}Endpoint.cs`, `{FeatureName}Validator.cs`. Handlers are `internal static` (or a plain
   class where siblings use one) and are called directly by the endpoint.
4. Put invariants in the aggregate or value object. The validator covers request shape and input
   ranges only. Load aggregates through `IWriteDbContext.Set<T>()`, save via `IUnitOfWork`, and project
   queries through `IReadDbContext.Query<T>()` without tracking.
5. Keep the endpoint thin: bind, authorize, validate with the repository's `ValidationEndpointFilter`,
   invoke the handler, translate the result to HTTP. Preserve the module's route prefix and
   `ProblemDetails` convention.
6. When the feature needs an external provider, create **only** the contract under
   `Contracts/Features/{FeatureNameForACL}/`:
   - `I{FeatureNameForACL}.cs` with one `Handle` method returning a `Task<...Response>`.
   - `{FeatureNameForACL}Request.cs` and `{FeatureNameForACL}Response.cs` as records.
   Do not create the HTTP client, Refit interface, provider DTOs, settings or registration here.
7. Propagate `CancellationToken` through handler, validator, EF calls and any outbound call. Do not
   use `.Result`, `.Wait()` or `Task.Run` over asynchronous I/O.
8. Add focused tests only when the changed business behavior needs them; never inside the feature folder.

## Verify

- Build the module and the dependent projects; run the focused tests.
- Confirm the handler is reachable: endpoint registered once, validator filter attached.
- Confirm the diff contains no cross-module reference, no public handler, and no invariant left in the
  endpoint.
- Report changed paths, commands run, and what could not be verified.

## Bounded scan

Read only: the target slice folder, the module's `Registration.cs`, the target aggregate and its
configuration, one sibling command and one sibling query slice, the relevant test project, and the
documentation reached through the index chain (`docs/README.md` → tree root → module index → feature
index → listed documents). Do not scan unrelated modules or the whole `docs/` tree. When the request
says `refactor`, scan only the named area.
