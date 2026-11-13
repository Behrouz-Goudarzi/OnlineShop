# Engineering Rules — .NET Solution

## First inspect, then change
- Read the relevant solution, project files, existing feature, tests, and conventions before editing.
- Preserve established architecture unless the task explicitly requires a migration.
- Change the smallest coherent vertical slice; do not refactor unrelated modules.
- Do not invent business rules. State assumptions and ask when a decision changes behavior.

## Architecture: modular monolith and vertical slices
- Organize business capabilities by module/bounded context, then by feature.
- Prefer a slice such as Modules/Orders/Features/PlaceOrder/
  containing its request/command, handler, validator, endpoint, and tests
  as appropriate to the existing project.
- Keep module boundaries explicit. Do not reference another module's
  internal domain model or persistence implementation directly.
- Integration between modules must use the existing public contract,
  application service, or domain/integration event where appropriate.
- Do not introduce a new project, shared abstraction, or infrastructure
  layer merely to satisfy a diagram.

## CQRS without MediatR
- Separate commands that change state from queries that read state.
- Implement handlers as ordinary application classes with explicit
  dependencies injected through the existing DI setup.
- Endpoints/controllers call the appropriate handler directly.
- Do not add MediatR, IRequest, IPipelineBehavior, or a custom mediator clone.
- Queries may project directly to read DTOs; do not hydrate aggregates
  merely to display data.

## DDD, SOLID, OOP
- Put business invariants in the appropriate domain entity, value object,
  or domain service; do not leave them solely in controllers or validators.
- Define aggregate boundaries from transaction consistency requirements,
  not from database tables.
- Use abstractions where they protect an actual boundary or enable
  meaningful substitution; avoid interfaces for every class.
- Prefer small cohesive classes, explicit names, encapsulation,
  composition, and dependency inversion at real architectural seams.
- Avoid anemic domain models where business behavior warrants a model;
  avoid artificial DDD ceremony for simple CRUD.

## Data and correctness
- Respect existing EF Core mappings, migrations, transaction boundaries,
  and module ownership of data.
- Propagate CancellationToken on async I/O where the codebase supports it.
- Consider concurrency, idempotency, authorization, and error handling
  when the feature's behavior requires them.
- Never add an outbox, event bus, or distributed workflow without a
  demonstrated consistency or integration need.

## Definition of done
- Add or update focused tests for changed business behavior and boundaries.
- Run the smallest relevant build/test command first; report what ran
  and what could not be verified.
- Before finishing, inspect the diff for unrelated edits and secrets.
- Never read, print, commit, or modify credentials and secret files.
