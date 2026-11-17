---
name: dotnet-vertical-slice
description: Router for .NET modular-monolith implementation skills. Select the focused skill for module scaffolding, feature slices, persistence, migrations, provider ACLs, structure validation, exceptions or logging, and apply the shared repository rules.
---

# .NET modular monolith — skill router

This skill no longer carries the implementation detail. It selects the focused skill and holds the rules
that apply to every one of them.

## Select the skill

| Request | Skill |
| --- | --- |
| Create or extend a module/service project, expose its endpoints, wire the API host | `module-scaffold` |
| One command or query inside an existing module; contract only when a provider is needed | `feature-slice` |
| Implement an external provider under `Infrastructures/ACLs` (Refit, Polly, settings, DTOs) | `external-provider-acl` |
| Create an EF Core migration without touching a database | `ef-migration` |
| DbContext, local context interface, per-aggregate EF configuration | `ef-dbcontext-configuration` |
| Gate before any of the above; audit structure, seedwork and kernel contracts | `module-structure-validation` |
| Failure paths, dedicated exceptions, `ThrowIf`, HTTP mapping | `exception-handling-pattern` |
| `ILogger` in the stated scope, stdout, levels, redaction | `structured-logging` |

Run `module-structure-validation` first whenever the target module already exists. A `BLOCKED` verdict
stops the run: do not invoke an implementation skill until the block is cleared.

## Shared rules

- **Smallest coherent change.** Touch only what the request names. Do not reorganize a module, rename
  existing files, or introduce an abstraction "for later".
- **Bounded scan.** Read the target scope, one sibling example, the shared contract it depends on, and the
  documentation reached through its index chain. Never browse the whole solution or `docs/` tree. When the
  request says `refactor`, scan only the named scope; never sweep the repository looking for work.
- **Documentation index chain.** `docs/README.md` → `docs/business/README.md` or `docs/tech/README.md` →
  module index → feature index → only the documents those indexes list. Report `index missing: <path>` or
  `stale-index: <path>`. When a run creates, edits or deletes a document, update its feature index, then
  its module index, in the same run. `docs/MIGRATION-<date>.md` is the only root-level exception.
- **CQRS without MediatR.** One slice per operation, handler called directly by the endpoint, invariants in
  the aggregate, validator for request shape only.
- **Boundaries.** No module references another module. Integration uses `Shared/Shared/Contracts` or a
  primitive identifier. Provider code lives only under `Infrastructures/ACLs/`.
- **Persistence.** `IReadDbContext.Query<T>()` for reads, `IWriteDbContext.Set<T>()` plus
  `SaveChangesAsync(cancellationToken)` for writes, one scoped module context per handler.
- **Layout authority.** The target tree — `Features/Commands/{FeatureName}/`, `Features/Queries/{FeatureName}/`,
  `Contracts/Features/{FeatureNameForACL}/`, `Infrastructures/ACLs/{ProviderName}/` — is the standard for
  **new** code. Existing modules keep `Features/{Area}/Commands/{FeatureName}/` until a request explicitly
  asks to refactor them.
- **Never invent.** No invented API, package version, provider endpoint, credential or business rule. If a
  signature is uncertain, open the file. If the repository is unavailable, say so instead of claiming
  verification.

## References

The router keeps the three design references; each skill links to them when it needs depth:

- [Seedwork contracts and safeguards](references/seedwork-contracts.md) — base types, persistence contracts,
  and the safeguard list. Read before using shared persistence or domain bases.
- [Domain modeling and design](references/domain-and-design.md) — aggregate boundaries, state transitions,
  value objects, domain events, consistency.
- [Errors, logging, and security](references/errors-logging-security.md) — errors, guards, logging,
  authorization, idempotency, secrets.

A reference records known contracts and limits; it is not proof that a path or signature is current.
Reopen the actual file.

## Verify

- The selected skill's own `Verify` section was executed.
- The diff contains only the named scope, with no public implementation type.
- Build and tests were run where practical; unrun checks are reported as not run, not as passed.
- Report: behavior implemented, paths changed, exact commands and outcomes, and remaining risks.

## Completion checklist

- [ ] The right focused skill was selected and its procedure followed.
- [ ] `module-structure-validation` passed, or its `BLOCKED` verdict was honored.
- [ ] Paths, signatures and framework versions match the inspected repository.
- [ ] Invariants live in the domain; queries stay side-effect free.
- [ ] Module boundaries and visibility are intact.
- [ ] Any document touched has its feature and module indexes updated.
