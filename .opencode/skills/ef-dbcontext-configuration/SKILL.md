---
name: ef-dbcontext-configuration
description: Create or extend a module's DbContext, its local context interface and the per-aggregate EF Core configurations under Persistence. Use for mapping, keys, conversions, indexes and seedwork registration.
---

# DbContext and configuration

## When to use

- A new aggregate or entity needs persistence in a module.
- A request asks for a `DbContext`, a `Persistence/` layout, or EF Core configuration for an aggregate.

Schema history belongs to `ef-migration`; feature behavior belongs to `feature-slice`.

## Refuse when

- `module-structure-validation` returned `BLOCKED` for the module.
- The mapping would read or write another module's tables, or register another module's context.
- The request would replace `Shared/Shared/Seedwork/Database` contracts with new local abstractions.
- The configuration belongs to a shared contract type: map it in its owning module, not here.

## Procedure

1. Read the module's existing `Persistence/`, a sibling module's context, and
   `Shared/Shared/Seedwork/Database` contracts.
2. Create or extend `Persistence/{ModuleName}DbContext.cs` deriving from `EfDbContext`. Expose one
   `DbSet` per aggregate root only:
   ```csharp
   internal DbSet<{AggregateRootName}> {AggregateRootNames} => Set<{AggregateRootName}>();
   ```
   Do not add `DbSet` properties for child entities that are reached through the aggregate.
3. Create or extend the module-local interface `Persistence/I{ModuleName}DbContext.cs`:
   `internal interface I{ModuleName}DbContext : IReadDbContext, IWriteDbContext { }`. Handlers depend on
   this interface, never on the shared aliases directly, so a handler always resolves its own module.
4. Create `Persistence/Configurations/{AggregateRootName}s/{AggregateRootName}Configuration.cs`
   implementing `IEntityTypeConfiguration<{AggregateRootName}>`:
   - `ToTable("{TableName}", "{Schema}")` with the module's schema.
   - Key with a value converter for a strongly typed ID and `ValueGeneratedNever()`.
   - `HasConversion` for value objects (`Currency` → its 3-character code, `Money` → its components).
   - `HasMaxLength`, required/optional, and `decimal(18,2)` for money.
   - Unique indexes and filtered indexes where the rule requires them.
   - Backing-field or owned-type mapping for encapsulated collections; never expose a public setter to
     make EF work.
5. Register configurations from the assembly (`ApplyConfigurationsFromAssembly`) or explicitly, matching
   the module's existing choice. Do not register the same configuration twice.
6. Register the context through the seedwork helper (`AddSeedworkDbContext<TDbContext>`), preserving the
   module's connection-string name and the local interface alias.
7. Do not put business invariants in the configuration. Constraints enforce storage rules; the aggregate
   enforces behavior.
8. Do not run a migration here; hand off to `ef-migration` when the schema must change.

## Verify

- `dotnet build` succeeds for the module and the startup project.
- The local interface resolves to the module's own scoped context (no last-registration ambiguity).
- A read path returns untracked results; a write path returns tracked aggregates.
- Report the mapped tables, indexes, conversions, and whether a migration is still pending.

## Bounded scan

Read only: the module's `Persistence/`, the target aggregate and its value objects, one sibling module's
context, `Shared/Shared/Seedwork/Database`, the module's `Registration.cs`, and the documentation
reached through the index chain. Do not scan other modules' persistence or the whole solution. When the
request says `refactor`, scan only the named module's persistence.
