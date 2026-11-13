---
name: dotnet-vertical-slice
description: Implement or refactor a .NET modular-monolith command/query vertical slice using rich-domain DDD, CQRS without MediatR, FluentValidation, and the repository's Seedwork. Use for feature work, domain behavior, application handlers, endpoints, validation, persistence mapping, and slice-level security and logging.
---

# .NET Modular Monolith Vertical Slices

## Scope

Implement the requested feature as the smallest coherent change within one module. Preserve the
repository's existing business behavior, module boundaries, persistence ownership, and conventions.

- Inspect actual repository code before designing new abstractions.
- Treat the layout and rules here as defaults for new code, not permission to reorganize an
  existing solution.
- Do not add MediatR, a mediator substitute, a generic repository framework, or speculative
  infrastructure.
- Follow an applicable repository instruction when it is stricter than this skill.
- Do not describe code as production-ready merely because it follows this structure.
- If module isolation, persistence ownership, or an existing contract conflicts with the request,
  explain the conflict and ask for the smallest necessary decision.

## Required reading

Read the reference that matches the work:

- Always read [Seedwork contracts and safeguards](references/seedwork-contracts.md) before using shared
  persistence or domain base types.
- Read [Domain modeling and design](references/domain-and-design.md) for aggregates, entities, value
  objects, state transitions, domain events, consistency, or cross-module design decisions.
- Read [Errors, logging, and security](references/errors-logging-security.md) for validation, error
  mapping, exceptions, guards, logging, authorization, input safety, idempotency, or secrets.

Resolve every reference against the current repository. A reference records known contracts and
limitations; it is not proof that a path, signature, package, or runtime behavior is still current.

## Workflow

### 1. Inspect the repository

Before writing files:

1. Read applicable repository instructions, solution and project files, `global.json` if present,
   and central package or build configuration.
2. Locate the target module, its `Registration.cs`, and the host's module-registration calls.
3. Inspect a similar command slice and query slice when available.
4. Inspect the relevant aggregate, EF Core mappings, error conventions, authorization policies,
   validation mechanism, and tests.
5. Identify the target framework, C# language version, EF Core version, database provider, and
   existing dependencies. Use only supported APIs.
6. Trace any cross-module dependency to its public contract or existing application boundary.

Do not invent missing repository APIs or assume a documented signature still exists. If the
repository is unavailable, state that limitation and provide a proposal rather than claiming that
paths or builds were verified.

### 2. Plan the change

State a brief checklist of files to create or modify using actual repository paths. Identify the
module, command or query, affected aggregate, endpoint, persistence impact, contract impact, and
registration change.

Clarify only blocking uncertainties such as business invariants, public contract changes,
authorization requirements, or ownership of a cross-module operation. Follow established conventions
for non-blocking details and state meaningful assumptions.

### 3. Implement

Implement only the parts the feature needs: domain behavior, command or query, handler, validation,
endpoint, persistence mapping, registration, and focused tests. Do not create empty layers,
placeholder classes, or speculative infrastructure.

### 4. Verify and report

- Inspect the diff for unintended changes, boundary violations, missing registration, and accidental
  public types.
- Build the affected project and dependent projects where practical. Run the repository's tests.
- Add or update focused tests for changed business behavior in the repository's test projects unless
  the request explicitly excludes tests. When a command asks for tests, include domain tests for
  invariants and slice tests for handlers and validation.
- Do not place tests inside a production feature folder.
- Do not apply migrations, contact live providers, or run destructive commands without authorization.
- Report changed files, implemented behavior, commands run, exact outcomes, and unresolved risks.
  Distinguish failed checks from checks that were not run.

## Module layout

This repository places modules under `Services/{ModuleName}/{ModuleName}`. For a new module, create
only the folders and files the feature needs, following the actual structure of sibling modules:

```text
Services/{ModuleName}/{ModuleName}/
|-- {ModuleName}.csproj
|-- Registration.cs
|-- Domain/
|   `-- {Area}/
|       |-- {AggregateRootName}.cs
|       |-- Entities/{EntityName}.cs
|       |-- ValueObjects/
|       |-- StronglyTypedIds/
|       |-- Enumerations/
|       |-- Events/                 # Optional
|       |-- Exceptions/             # When domain conventions require them
|       `-- StateMachine/           # Optional
|-- Features/
|   `-- {Area}/
|       |-- Commands/{FeatureName}/
|       |   |-- {FeatureName}Request.cs
|       |   |-- {FeatureName}Handler.cs
|       |   |-- {FeatureName}Endpoint.cs
|       |   `-- {FeatureName}Validator.cs
|       `-- Queries/{FeatureName}/
|           |-- {FeatureName}Request.cs
|           |-- {FeatureName}Handler.cs
|           |-- {FeatureName}Endpoint.cs
|           `-- {FeatureName}Validator.cs
|-- Persistence/
|   |-- {ModuleName}DbContext.cs
|   |-- Migrations/
|   `-- Configurations/{AggregateRootName}s/
|       `-- {AggregateRootName}Configuration.cs
|-- Contracts/
|   `-- Features/I{FeatureName}Acl.cs
`-- Infrastructures/
    `-- ACLs/                      # Only when the request includes provider work
```

Existing modules vary between direct `Features/{CommandGroup}` folders and an aggregate or area
folder. Follow a sibling slice in the target module instead of reorganizing it to fit this example.
Preserve existing names, including root-level `Migrations/` when already used. Reuse established
request and response DTO locations. Add a validator only when input rules exist.

## Boundaries and visibility

- Implementation types are `internal` by default: commands, queries, handlers, validators, endpoint
  mapping classes, domain types, EF configurations, DbContext, and ACL implementations.
- Types intentionally crossing an assembly boundary are `public`: module registration and its
  host-facing methods, shared contracts and exposed DTOs, and integration-event contracts.
- Public signatures must not expose less-accessible implementation types.
- Do not make entities, handlers, or DbContext public so another module can access them.
- Communicate across modules through explicit contracts or existing integration events. Do not
  access another module's entities, tables, DbContext, or repositories.
- Keep the domain independent of HTTP, Refit, EF-specific behavior, and provider DTOs. Put
  infrastructure behavior in persistence configuration or adapters.
- Verify that assembly scanning discovers internal handlers, validators, and EF configurations.
  Prefer explicit registration when the configured scanner does not support them.

## CQRS and application behavior

### Commands

- Use ordinary handler classes with explicit constructor injection. Endpoints invoke handlers
  directly.
- Do not use MediatR, `IRequest`, pipeline behaviors, or a custom mediator.
- Load existing aggregates through the tracked write path, invoke domain methods, and persist
  through the module's unit of work.
- Prefer one aggregate and one commit per command. When multiple aggregates must change atomically,
  make the transaction boundary explicit and keep it inside the same module and context.
- Do not introduce distributed transactions or mutate unrelated aggregates implicitly.

### Queries

- Use the read-side abstraction and project to response DTOs in the database where supported.
- Never return entities or `IQueryable` through HTTP or module contracts.
- Do not mutate state or call `SaveChangesAsync` from a query handler.
- Avoid unnecessary materialization, N+1 queries, and unbounded collections. Use deterministic
  ordering and the repository's bounded pagination convention for lists.

### Domain calls

- Enforce domain invariants in aggregate factories, constructors, and behavior methods.
- Expose behavior rather than public setters that bypass invariants.
- Keep aggregate collections encapsulated and read-only to callers.
- Read [Domain modeling and design](references/domain-and-design.md) before choosing aggregate
  boundaries, equality semantics, domain events, or multi-aggregate consistency.

## Shared Seedwork persistence

Reuse `OnlineShop.Shared.Seedwork.Database`; do not duplicate it per module or alter it for one
feature.

- `IReadDbContext.Query<TEntity>()` returns an untracked `IQueryable<TEntity>`.
- `IWriteDbContext : IUnitOfWork` exposes tracked `Set<TAggregate>()`.
- `IUnitOfWork` exposes only synchronous and asynchronous save methods. Do not call nonexistent
  transaction members.
- Use the asynchronous save path and propagate cancellation.
- Verify that a handler's read abstraction, write abstraction, and unit of work resolve to the same
  scoped module context.
- Use database constraints for required uniqueness. An application existence check alone is
  race-prone.
- Do not hold a transaction open across a remote HTTP call. Use an existing outbox or inbox when
  reliable external delivery actually requires one.
- Generate migrations only when requested or required by repository workflow. Inspect generated
  changes and do not apply them automatically.

Read [Seedwork contracts and safeguards](references/seedwork-contracts.md) for exact signatures and known
limitations.

## Validation and endpoints

- Use FluentValidation for request shape and input rules. Domain invariants remain enforced in the
  domain even when validation checks related inputs.
- Verify that validation is invoked before the handler. DI registration alone does not run it.
- Use `ValidateAsync(..., cancellationToken)` when validation performs asynchronous work. Follow the
  repository's validation-response convention.
- Keep endpoints thin: bind input, enforce the configured authorization policy, validate, invoke the
  handler, and translate the result to HTTP.
- Preserve route, DTO, versioning, status-code, and `ProblemDetails` conventions.
- Enforce resource and tenant ownership at the application boundary. Do not trust client-supplied
  identity or tenant IDs.
- Propagate `CancellationToken` through handlers, validation, EF operations, and outbound calls. Do
  not use `.Result`, `.Wait()`, or `Task.Run` to wrap asynchronous I/O.

Read [Errors, logging, and security](references/errors-logging-security.md) when implementing
exception mapping, guards, logging, or security controls.

## Contracts and provider adapters

- Put consumer-owned contracts under the module's established `Contracts` area.
- Contracts use stable request and response types and must not expose EF types, aggregates, or
  provider-specific DTOs.
- Reuse existing contracts when implementing a slice. If one is missing, identify the consumer and
  dependency and propose only the contract the feature requires.
- Do not modify provider adapters under `Infrastructures/ACLs/` unless the request includes provider
  work.
- When provider work is requested, follow the repository's existing choice of an in-module adapter
  or separate provider project. Do not mix the two approaches.
- Keep provider DTOs private to the adapter, map them to consumer-owned models, and inject validated
  settings. Use configured secret sources and the existing HTTP timeout and resilience policy.

## Completion checklist

- [ ] Paths, APIs, framework versions, and DI behavior match the inspected repository.
- [ ] Domain invariants are enforced in the domain, not only in validators.
- [ ] Queries are untracked and side-effect-free; commands use tracked aggregates.
- [ ] Persistence services resolve to the correct module's scoped context.
- [ ] Validation, authorization, DI, and endpoint mapping are wired and executable.
- [ ] Cancellation and established error mappings are preserved.
- [ ] Module boundaries remain intact and no unrelated change was introduced.
- [ ] Focused tests cover changed business behavior unless tests were explicitly excluded.
- [ ] Applicable security, concurrency, idempotency, and secret-handling risks were addressed.
- [ ] The diff was inspected and the build and test results are reported accurately.

## Final response

Keep the response concise and self-contained:

1. Implemented behavior and important design choices.
2. Created and modified paths.
3. Verification commands and results, including checks that were not run.
4. Assumptions, pending migrations, missing provider work, or remaining risks.
