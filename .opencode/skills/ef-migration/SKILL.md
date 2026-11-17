---
name: ef-migration
description: Create an EF Core migration for a module's model change and inspect it, without applying it to any database. Use when a persistence model changed and a migration is requested.
---

# EF migration

## When to use

- An aggregate, entity, value object or configuration changed in a way that alters the schema.
- A request explicitly asks to create a migration for a module.

Mapping and configuration changes belong to `ef-dbcontext-configuration`; run this skill after it.

## Refuse when

- No model change exists. Do not create an empty migration to "keep history".
- `ef-dbcontext-configuration` has not finished for the changed aggregate.
- The request asks to apply the migration. **This skill never runs `dotnet ef database update`**, never
  starts the host to auto-migrate, and never touches a database.
- The migration would rename or drop a column without an agreed data-preservation decision.

## Procedure

1. Identify the module, its DbContext, and the migrations folder actually used by that module:
   - `Services/{ModuleName}/{ModuleName}/Persistence/Migrations/`
   - or the project-root `Migrations/` where the module already keeps it.
   Preserve the existing location; do not reorganize.
2. Confirm the startup project. The composition root is `Presentations/Api`.
3. Create the migration only:
   ```sh
   dotnet ef migrations add {MigrationName} \
     --project Services/{ModuleName}/{ModuleName}/{ModuleName}.csproj \
     --startup-project Presentations/Api/Api.csproj \
     --context {ModuleName}DbContext
   ```
4. Inspect the generated `*_{MigrationName}.cs`, its `.Designer.cs`, and the model snapshot:
   - The migration contains only the intended table, column, index or constraint changes.
   - No other module's schema is touched.
   - Destructive operations are intentional and explained.
5. When the migration is wrong, remove it and regenerate:
   ```sh
   dotnet ef migrations remove --project Services/{ModuleName}/{ModuleName}/{ModuleName}.csproj \
     --startup-project Presentations/Api/Api.csproj --context {ModuleName}DbContext
   ```
   Do not hand-edit a generated migration unless the change cannot be expressed otherwise.
6. Record the migration name and what it adds. State clearly that it was not applied.

## Verify

- `dotnet build` succeeds for the module and the startup project.
- `git status` shows only the expected migration, designer and snapshot files.
- `grep -F "database update"` over the changed files returns nothing.
- Report: migration name, affected table(s), the exact commands run, and that no database was updated.

## Bounded scan

Read only: the module's `Persistence/`, its `Migrations/`, the changed aggregate and configuration,
`Presentations/Api` project file, and `.opencode/skills/ef-migration` instructions. Do not scan other
modules' migrations or the whole solution. When the request says `refactor`, scan only the named module.
