---
name: module-structure-validation
description: Validate a module's folder structure, visibility, seedwork and kernel contracts before any implementation skill runs, and block the run when a rule is violated. Use as the gate before scaffolding, feature, persistence, ACL or migration work.
---

# Module structure validation

## When to use

- Before every invocation of `module-scaffold`, `feature-slice`, `ef-dbcontext-configuration`,
  `external-provider-acl` or `ef-migration`.
- A request asks to audit, review or refactor a module's structure.
- A run is about to introduce a new aggregate, contract or provider project.

## Refuse when

- The target module cannot be located. Report `BLOCKED: module not found` and stop.
- The request is purely about documentation or configuration outside `Services/`.

## Procedure

Run every check against the target module only, and record each as `PASS`, `FAIL` or `N/A` with the
evidence path.

**Structure**
1. Project at `Services/{ModuleName}/{ModuleName}/{ModuleName}.csproj`.
2. `Registration.cs` exists and exposes the module's persistence, feature and endpoint entry points.
3. Aggregate folders are plural: `Domain/{AggregateRootName}s/`.
4. Feature folders hold one operation each: `Commands/{FeatureName}/` or `Queries/{FeatureName}/`, with
   `{FeatureName}Request.cs`, `{FeatureName}Handler.cs`, `{FeatureName}Endpoint.cs`,
   `{FeatureName}Validator.cs` (validator optional only when no input rule exists).
5. Persistence holds `Persistence/{ModuleName}DbContext.cs`, `Persistence/Migrations/`, and
   `Persistence/Configurations/{AggregateRootName}s/{AggregateRootName}Configuration.cs`.
6. No test project or test file inside `Services/`.

**Visibility and boundaries**
7. Implementation types are `internal`. Only `Registration.cs`, `Contracts/` types and shared contracts
   are `public`.
8. No `ProjectReference` to another module. `grep` the project file for `Services/`.
9. No MediatR, `IRequest`, `IPipelineBehavior`, or a mediator substitute.
10. One `DbSet` per aggregate root; no `DbSet` for child entities.

**Seedwork contracts** (`Shared/Shared/Seedwork`)
11. Aggregates derive from `AggregateRoot<TKey>`; entities from `Entity<TKey>`; value objects from
    `ValueObject`; enumerations from `Enumeration`.
12. Strongly typed IDs implement `IStronglyTypedId<Guid>` and reject `Guid.Empty`.
13. Persistence uses `IReadDbContext.Query<T>()` and `IWriteDbContext.Set<T>()`, with
    `SaveChangesAsync(cancellationToken)`.
14. The module has a local context interface `I{ModuleName}DbContext : IReadDbContext, IWriteDbContext`.
15. No invented members: no `BeginTransactionAsync`, `CommitAsync`, `IDbReadOnly<T>`, `IDbWrite<T>`.

**Kernel contracts** (`Shared/Shared/Kernel`, namespace `OnlineShop.Shared.Kernel`)
16. Simple argument guards use `Guard.NotEmpty` / `Guard.Positive` where they fit.
17. Failure paths that need a result use `Result`; state violations use the domain exception pattern,
    not a `Result` returned alongside a thrown exception.
18. No duplicated local `Guard`/`Result` copy inside a module.

**Wiring**
19. The module is registered exactly once in the host composition root.
20. Endpoints keep the module's route prefix and authorization policy.

## Output

Return exactly one of:

- `PASS` — every applicable check passed; list the checks with their evidence path.
- `BLOCKED` — at least one check failed. Stop. Do not invoke any implementation skill. Report:
  1. the failed checks with file paths and line numbers,
  2. the owning skill that must run first,
  3. the smallest change that would clear the block.

A warning that does not break a rule is reported as `NOTE` and does not block.

## Verify

- Every `PASS` cites a real path inspected in this run.
- No check is marked `PASS` from memory; reopen the file.
- The final verdict line is machine-readable: `VERDICT: PASS` or `VERDICT: BLOCKED`.

## Bounded scan

Read only: the target module's project file, `Registration.cs`, `Domain/`, `Features/`, `Persistence/`,
`Contracts/`, `Infrastructures/`, the host registration file, `Shared/Shared/Seedwork`,
`Shared/Shared/Kernel`, and the documentation reached through the index chain. Do not scan other
modules, unrelated tests, or the whole `docs/` tree. When the request says `refactor`, scan only the
named module.
