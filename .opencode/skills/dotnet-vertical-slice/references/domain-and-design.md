# Domain modeling and design

Read this reference when a change affects aggregate boundaries, business invariants, state
transitions, value semantics, domain events, consistency, or reusable design decisions. Apply the
repository's established patterns when they differ; report a conflict instead of silently changing
behavior.

## Bounded contexts and aggregates

- Use the bounded context's ubiquitous language in types, methods, events, and errors.
- Do not share domain entities between bounded contexts. Keep a shared kernel small and explicitly
  owned.
- Treat an aggregate as a transaction and consistency boundary, not a table grouping.
- Reference other aggregates by identity. Do not expose mutable cross-aggregate object graphs.
- Change aggregate children through their root. Do not create a repository for every entity.
- Do not introduce a saga, outbox, or distributed workflow for architectural appearance. Make
  eventual consistency explicit only when the business workflow needs it.

## Invariants and transitions

- Every public domain operation must leave its aggregate valid.
- Validate preconditions before mutation. A failed operation must not leave a partially mutated
  aggregate that a later save can persist.
- Model legal state transitions explicitly. Do not allow arbitrary status setters.
- Use policies, specifications, or state machines only when they clarify meaningful reusable rules.
  Do not wrap every condition in a new abstraction.
- Put aggregate-specific custom exceptions under the repository's aggregate exception area and use
  the conventions in [Errors, logging, and security](errors-logging-security.md).

## Identity, values, money, and time

- Entities have stable identity. Value objects have immutable value semantics.
- Define equality, normalization, and EF mapping deliberately. Account for any known limitation in
  the shared entity base rather than assuming identity comparison is type-safe.
- Use `decimal` with an explicit currency, scale, and rounding policy for money. Never use binary
  floating point for monetary amounts and never assume a conversion rate.
- Obtain currency behavior from the repository's actual currency implementation before depending on
  it.
- Use `DateTimeOffset` for instants and keep one consistent UTC policy. Distinguish an instant from a
  local business date.
- Obtain current time in orchestration or through an existing clock abstraction. Pass it into
  deterministic domain behavior instead of scattering `DateTimeOffset.UtcNow` through rules.

## Domain events and consistency

- Raise immutable, past-tense domain events only after a valid transition.
- Avoid entity references and sensitive payloads in events.
- Specify dispatch timing, failure behavior, and transaction ownership.
- Do not treat a non-durable in-process dispatcher as reliable delivery or exactly-once messaging.
- Use a transactional outbox and idempotent consumers only when durable cross-boundary delivery is
  an actual requirement and the repository has an approved mechanism.

## Clean code and OOP

Apply these as review criteria, not as a claim that every design has one universal form:

- **Clarity:** use intention-revealing domain names, cohesive methods, explicit units, named
  constants, and guard clauses. Avoid magic values, boolean mode arguments, deep nesting, dead code,
  and commented-out implementations. Comments explain reasons and constraints.
- **Simplicity:** prefer the smallest correct solution. Remove duplicated business knowledge, but do
  not merge unrelated slices because their syntax resembles each other. Do not impose arbitrary
  line-count limits.
- **Encapsulation:** expose behavior over writable state. Use the narrowest visibility and immutable
  DTOs or value objects where practical. Avoid downcasts, mutable global state, and inheritance used
  only to reuse a few lines.
- **Composition:** prefer composition unless inheritance expresses a genuine substitutable
  relationship or uses an established base type. Seal concrete types when extension is not intended
  and the framework allows it.
- Respect nullability. Do not use the null-forgiving operator without a justified invariant.
- Dispose owned resources with `using` or `await using`; do not dispose container-owned services.
- Follow `.editorconfig`, analyzers, and existing formatting. Do not suppress warnings broadly.
- Avoid reflection or dynamic dispatch in feature code when a type-safe alternative is sufficient.

## SOLID

- **Single Responsibility:** separate domain rules, application orchestration, HTTP mapping,
  persistence, and provider translation by their reasons to change.
- **Open/Closed:** use small strategies or policies at demonstrated variation points. Do not build a
  speculative plugin framework.
- **Liskov Substitution:** derived types preserve observable contracts and invariants. Do not
  strengthen preconditions, weaken postconditions, or implement supported operations by throwing
  `NotSupportedException`.
- **Interface Segregation:** keep consumer-focused contracts small. Avoid interfaces that force
  consumers to depend on unused operations.
- **Dependency Inversion:** depend on stable contracts at infrastructure boundaries and inject
  dependencies explicitly. Do not add service location or an interface for every concrete handler.

## Component principles

Treat modules and assemblies as components. Apply these principles proportionally rather than
creating a package for every folder:

- **Reuse/Release Equivalence:** reusable contracts belong to a coherent, owned, versioned unit.
- **Common Closure:** group code that changes for the same business reason.
- **Common Reuse:** do not force consumers to depend on unrelated provider packages or internal
  details.
- **Acyclic Dependencies:** keep the project graph acyclic. Resolve cycles through contract ownership
  or orchestration, not reverse references or blanket `InternalsVisibleTo`.
- **Stable Dependencies:** volatile infrastructure depends on stable contracts, never the reverse.
- **Stable Abstractions:** highly shared stable components expose minimal useful abstractions.
- Review new project references and transitive packages. Keep composition at the host boundary and
  explicitly handle contract compatibility.
