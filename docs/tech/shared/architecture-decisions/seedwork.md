## 2. Shared seedwork contracts

### 2.1 Entity and aggregate roots

- `Entity<TKey>` owns `Id`, exposes `IReadOnlyCollection<IDomainEvent> DomainEvents`, and provides protected `AddDomainEvent`.
- Entity equality is based on `Id`.
- `AggregateRoot<TKey>` is the marker/base for transaction-consistency roots.
- Domain events are supported by any tracked `IHasDomainEvents` entity, including child entities.

### 2.2 Value objects

- `ValueObject.Equals` requires:
  1. the other object is a `ValueObject`;
  2. the runtime types match;
  3. all equality components match in order.
- `GetHashCode` is derived from the same equality components.
- Value objects are immutable and are persisted as owned types where applicable; they do not get their own `DbSet`.

### 2.3 Domain event dispatch

- Collection: `EfDbContext` gathers events from all tracked `IHasDomainEvents` entities **before** saving.
- Commit: the normal `SaveChanges`/`SaveChangesAsync` runs first.
- Cleanup: every tracked entity's event list is cleared after a successful save.
- Dispatch: `IDomainEventDispatcher` is resolved from DI and invoked after commit; handlers are resolved per event type through `IDomainEventHandler<TEvent>`.
- Registration: the API composition root registers `IDomainEventDispatcher` as scoped.
- The mechanism is active but intentionally minimal: no outbox, message broker, or distributed workflow was added.

### 2.4 Domain enumerations

- `Enumeration` exposes `Id`, `Name`, `Title`, and is compared by runtime type + `Id`.
- `GetAll<T>` supports both static fields and static properties.
- `FromValue<T>` and `FromName<T>` are the only approved conversion helpers.
- Project-wide rule: compare against static instances (`x.Status == ProductStatus.Published`), never against hard-coded numeric or string values.
- Boundary rule: API request strings are converted once with `Enumeration.FromName<T>`; domain code must not contain string `switch` statements.

### 2.5 Strongly typed IDs

- Shared marker: `IStronglyTypedId<TValue>`.
- Each bounded context defines its own record-struct IDs, for example:
  - Orders: `OrderId`, `OrderLineId`, `CatalogProductId`, `PaymentChannelId`
  - Cart: `CartId`, `CartLineId`, `CatalogProductId`
  - Payments: `PaymentChannelId`, `AccountingAccountId`
  - Accounting: `AccountId`, `JournalEntryId`, `JournalLineId`
  - Engagement: `FavoriteId`, `CommentId`, `CustomerId`, `CatalogProductId`
  - Inventory: `CatalogProductId`, `SupplierId`, `StockLocationId`, `PurchaseReceiptId`, `StockLedgerEntryId`
  - Catalog: `ProductId`, `CategoryId`, image/bundle/policy/related-product IDs
- EF Core value conversions map these IDs to their underlying `Guid` columns.

### 2.6 Persistence abstractions

- `IReadDbContext.Query<T>()` is the read path: no tracking, `WITH (NOLOCK)`, suitable for DTO projections.
- `IWriteDbContext.Set<T>()` is the write path and exposes `IUnitOfWork`.
- `EfDbContext` implements both and is the base for module `DbContext`s.
- Each module exposes only its own context contract (`ICatalogDbContext`, `IOrdersDbContext`, `ICartDbContext`, `IEngagementDbContext`, `IPaymentsDbContext`, `IAccountingDbContext`, `IInventoryDbContext`).
- Handlers depend on the module contract, never on another module's `DbContext`.

---
