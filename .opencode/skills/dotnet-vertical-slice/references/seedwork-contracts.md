# Seedwork contracts and safeguards

This reference reflects the current repository sources under `Shared/Shared/Seedwork`. Reopen the
actual files before implementation because a reference can become stale. Use repository contracts,
never a remembered or invented signature.

## Domain base types

Namespace `OnlineShop.Shared.Seedwork`:

- `Entity<TKey> where TKey : notnull` has a protected constructor, `Id` with `protected init`,
  domain-event collection methods, and equality based on `TKey` alone.
- `AggregateRoot<TKey>` derives from `Entity<TKey>` and adds no generic aggregate constraint beyond
  the key.
- `IStronglyTypedId<out TValue>` exposes `TValue Value { get; }`.
- `ValueObject` compares runtime type and equality components. Concrete classes must enforce
  immutability, normalization, and collection equality where needed.
- `Enumeration` provides immutable `Id`, `Name`, and `Title`, reflection-based `GetAll<T>()`,
  `FromValue<T>(int)`, and `FromName<T>(string)`.
- `IDomainEvent` exposes `DateTimeOffset OccurredOn { get; }`.

Namespace `OnlineShop.Shared.Seedwork.ValueObjects`:

- `Currency` exposes `IRR` and `TOM`, a currency `Code`, a `Symbol`, and a persisting
  `FromCode(string?)` parser.
- `Money` carries `decimal Amount` and `Currency`, with explicit `FromRial`, `FromToman`, `ToRial`,
  and `ToToman` operations.
- Before using or changing a conversion or rounding rule, confirm the business rule rather than
  assuming the current implementation is universal.

`CurrencyOptions`, in namespace `OnlineShop.Shared.Seedwork`, binds section `Currency` and exposes
`DisplayCurrency` and `PaymentCurrency`.

## Persistence base types

Namespace `OnlineShop.Shared.Seedwork.Database`:

```csharp
public interface IReadDbContext
{
    IQueryable<TEntity> Query<TEntity>() where TEntity : class;
}

public interface IWriteDbContext : IUnitOfWork
{
    DbSet<TAggregate> Set<TAggregate>() where TAggregate : class;
}

public interface IUnitOfWork
{
    int SaveChanges();
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

- `EfDbContext` implements the read and write interfaces. `Query<TEntity>()` applies
  `AsNoTracking()` and `TagWith("WITH (NOLOCK)")`.
- `AddSeedworkDbContext<TDbContext>` registers a context plus scoped `IReadDbContext`,
  `IWriteDbContext`, and `IUnitOfWork` aliases.
- Existing modules commonly register their concrete context and a module-local interface such as
  `IOrdersDbContext : IReadDbContext, IWriteDbContext`. Follow the target module's actual pattern.
- `IDomainEventHandler<in TEvent>` exposes `HandleAsync(TEvent, CancellationToken)`.
  `IDomainEventDispatcher` exposes `DispatchAsync(IReadOnlyCollection<IDomainEvent>, CancellationToken)`.
- `DomainEventDispatcher` discovers handlers by runtime event type and invokes them sequentially
  through reflection.

## Required safeguards

1. **Use the actual contracts.** Do not invent `IDbReadOnly<T>`, `IDbWrite<T>`,
   `BeginTransactionAsync`, `CommitAsync`, or generic aggregate constraints.
2. **Avoid ambiguous global resolution.** Unqualified shared interfaces can resolve to the last
   registered module context. Use a module-local context interface, keyed registration, or another
   existing mechanism that binds a handler to its own module.
3. **Treat `TagWith` as a comment.** `WITH (NOLOCK)` in `TagWith` is not a SQL Server table hint and
   provides no isolation semantics. Do not copy it as a concurrency control.
4. **Do not invent transactions.** The shared unit of work exposes save methods only. If a command
   requires an explicit transaction, use a context-specific mechanism already present in the
   repository or propose an explicit contract change.
5. **Respect event timing.** Domain events are collected before save and cleared before dispatch.
   Dispatch is not guaranteed after an outer transaction commits, and a dispatcher failure can leave
   committed data without delivered events. Do not describe this as durable, reliable, or
   exactly-once delivery. Use an approved outbox for durable integration delivery.
6. **Verify dispatcher registration.** The dispatcher uses EF service lookup and handlers must be
   registered for discovery. Inspect the host registration rather than assuming a null check makes
   the dependency optional.
7. **Use asynchronous saves.** The synchronous save path blocks on asynchronous event dispatch.
   Application code should use `SaveChangesAsync` with cancellation.
8. **Account for entity equality.** `Entity<TKey>.Equals` compares the ID but not the concrete
   entity type. Different entity types can compare equal when they share the same key. Do not rely
   on that equality across mixed entity types or transient/default IDs.
9. **Handle enumeration edge cases.** `CompareTo` orders unrelated enumeration types by ID and
   returns `1` for a null or unrelated value. `GetAll<T>()` can duplicate values exposed as both a
   static field and property. Validate input at boundaries rather than treating arbitrary user input
   as a server fault.
10. **Enforce value semantics explicitly.** The base value-object class does not provide immutability,
    normalization, nonempty IDs, or deep collection equality. Do not mutate equality components after
    using a value as a dictionary key.
11. **Commit only to inspected APIs.** Confirm target-framework, package, and language-version
    support before using collection expressions, primary constructors, or `ThrowIf*` APIs.
