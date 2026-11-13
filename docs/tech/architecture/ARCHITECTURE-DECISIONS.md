> Source: `.opencode/knowledge/session-orders.md`, moved 2026-11-12 because architecture
> decisions are business knowledge. Content unchanged.

# Session Architectural State — DDD / Rich Domain

- **Date:** 2026-11-11
- **Scope:** Catalog, Orders, Cart, Engagement, Payments, Accounting, Inventory, API composition, Storefront/BackOffice contracts
- **Status:** Final approved decisions, reflected in the implementation
- **Supersedes:** client-supplied order pricing, anemic Engagement entities, string-based Catalog discriminators, grouped Cart/Inventory endpoint files, component-only `ValueObject` equality

---

## 1. Governing decisions

| ID | Decision | Consequence |
|---|---|---|
| D1 | `ValueObject` equality is type-aware | Two different value-object types with identical components are never equal |
| D2 | Aggregates own domain events; `EfDbContext` dispatches them after a successful save | Events are dispatched only after a successful local save; no outbox/event bus was introduced |
| D3 | Commerce prices are server-authoritative | Orders and Cart resolve product name, price, discount tiers, and quantity policy from Catalog snapshots; client price/name are not accepted |
| D4 | Catalog is the reference Rich Domain implementation | Other bounded contexts follow its aggregate-first structure, feature slices, and persistence conventions |
| D5 | One bounded context per service project | Each service owns its domain, features, `DbContext`, EF configurations, and migrations |
| D6 | One vertical slice per operation | Command/query, handler, request/response, validator, and endpoint live together |
| D7 | Strongly typed IDs at aggregate boundaries | Orders, Cart, Payments, Accounting, Engagement, Inventory, and Catalog use record-struct IDs instead of raw `Guid` in domain APIs |
| D8 | Domain `Enumeration` instances are the only valid discriminator values | Static instances are used for comparison; string input is resolved once at the boundary via `Enumeration.FromName` |
| D9 | No MediatR, generic repository, or custom mediator | Minimal API endpoints call static application handlers directly |
| D10 | Cross-module integration uses public contracts or ID-only references | No service references another service's domain or persistence project |
| D11 | UI hosts are anti-corruption boundaries | Storefront/BackOffice clients map HTTP DTOs; no host or backend domain type leaks into the other side |
| D12 | Validation is layered, not duplicated as business logic | Request shape is validated by FluentValidation; invariants remain in aggregates/value objects |

---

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

## 3. Domain logic by bounded context

### 3.1 Catalog — reference model

Catalog is the reference implementation for aggregate-first design.

| Area | Approved rule |
|---|---|
| Product state | `Draft → Published → Archived`; archived products are immutable |
| Publication prerequisites | Name, description, category, positive price, valid quantity policy, default image with alternative text, and at least one bundle item for bundles |
| Pricing | Quantity pricing policy is driven by `SalesUnit`; price changes close the current price-history row and append a new one |
| Discounts | `DiscountPolicy` uses `DiscountPolicyKind` and `DiscountType` enumerations; active policies are selected by priority; a non-stackable policy wins exclusively, otherwise stackable policies apply in order |
| Rounding | Monetary results are rounded to two decimals, away from zero |
| Bundle | A bundle must contain at least one item |
| Tags | Maximum 20 normalized tags |
| Related products | No self-reference; unique product + relation kind; maximum 24; display order is maintained |
| Images | Exactly one default image; removing the default promotes the next image; display order is re-sequenced |
| Category link | `CategoryId` is an ID reference; no navigation property and no cross-aggregate FK |

The Catalog snapshot reader used by other modules exposes only `ProductStatus.Published` products.

### 3.2 Orders

Aggregate: `Order : AggregateRoot<OrderId>`. Child: `OrderLine : Entity<OrderLineId>`.

| Area | Approved rule |
|---|---|
| Customer identity | `CustomerId` comes from the authenticated principal; `CustomerName` is required and trimmed |
| Line identity | A product may appear only once per order |
| Line validation | Non-empty product ID, non-empty name, non-negative unit price, positive quantity, discount in `[0, 100]` |
| Line total | `round(unitPrice × quantity × (1 − discountPercent / 100), 2)` away from zero |
| Draft-only mutations | Lines, payment channel, idempotency key, and other draft edits are rejected after the order leaves `Draft` |
| Payment start | `BeginPayment(expiresAt)` requires a draft order, at least one line, and a future expiry; sets `PendingPayment` |
| Confirm | `Confirm()` starts payment with a 20-minute expiry |
| Paid | `MarkPaid()` is valid only from `PendingPayment` |
| Expiry | `Expire(now)` is valid only from `PendingPayment` and only when the payment deadline has passed |
| Cancel | Allowed from `Draft`, `PendingPayment`, `Paid`, or `Processing` |
| Refund | Allowed from `Paid`, `Processing`, `Shipped`, or `Delivered` |
| Status transitions | `PendingPayment → Cancelled/Canceled`; `Paid → Processing/Cancelled/Canceled/Refunded`; `Processing → Shipped/Cancelled`; `Shipped → Delivered`; terminal states accept no transition |
| Legacy status values | Persisted numeric values 1–6 are retained; `Confirmed` remains an alias of `PendingPayment` for compatibility |

**Create-order application flow (approved):**

1. `Idempotency-Key` header is required and limited to 128 characters.
2. A replay with the same key returns the existing order when the caller owns it or is BackOffice/Admin.
3. The customer ID is taken from `NameIdentifier`; the customer name is taken from the email claim, falling back to the request value.
4. Product snapshots are fetched in one batch through `IProductSnapshotReader.GetManyAsync`.
5. Missing or unpublished products are rejected with `400`.
6. Quantities must be whole numbers, within minimum/maximum, and aligned with the configured increment.
7. Name, unit price, and discount percentage are taken from the Catalog snapshot, never from the request.
8. Payment channel is optional; a draft order is valid without it.
9. Shipping method and zone must be supplied together; a delivery slot requires a method; customer confirmation requires shipping selection.
10. Shipping fee is calculated server-side through `IShippingQuoteReader`; an invalid method/zone/slot is rejected with `400`. The request's `ShippingFee` value is not used as authority.
11. The unique database index on the idempotency key is the final arbiter if two requests race.
12. The response contains `Id`, `Status`, `Total`, `ShippingFee`, and `Currency`.

**Read/status rules:**

- BackOffice/Admin see all orders; customers see only orders matching their `CustomerId`.
- Paging is normalized to page ≥ 1 and page size 1–100.
- Status changes are BackOffice-only at the endpoint; the handler also contains an ownership guard for non-admin callers, and the aggregate enforces the transition table.

### 3.3 Cart

Aggregate: `Cart : AggregateRoot<CartId>`. Child: `CartLine : Entity<CartLineId>`.

| Area | Approved rule |
|---|---|
| Authority | The server owns cart contents, prices, discounts, and totals |
| Product snapshot | `Add`/`Set` require a current `CatalogProductSnapshot`; line data is refreshed from that snapshot |
| Quantity | Must be a positive integer within `[MinimumQuantity, MaximumQuantity]` and aligned with `Increment` |
| New line | Starts from the snapshot name, unit price, weight flag, policy, and tier discount |
| Existing line | Re-priced from the current snapshot and increased by the requested quantity |
| Set | The line must already exist; quantity < 1 is handled by the caller as removal |
| Remove | Idempotent: removes the line when present |
| Discount | The highest applicable tier (`MinimumQuantity ≤ quantity`) determines the percentage |
| Line money | `Gross = round(unitPrice × quantity, 2)`; `Total = round(Gross × (1 − discountPercent / 100), 2)` |
| Currency | Injected configured currency; default is IRR |
| Concurrency | `DbUpdateConcurrencyException` maps to `409 Conflict`; the UI re-reads the server cart once and retries the mutation |
| Cart identity | `X-Cart-Id` header is required and must be a non-empty GUID; a missing cart is created on demand |
| Persistence | Cart token is memory-only in the browser; it is not written to browser storage |

**Endpoint slices (approved split):**

- `GET /api/cart` — `Queries/GetCart/GetCartEndpoint`
- `POST /api/cart/items` — `Commands/AddCartItem/AddCartItemEndpoint`
- `PUT /api/cart/items/{productId:guid}` — `Commands/SetCartItemQuantity/SetCartItemQuantityEndpoint`
- `DELETE /api/cart/items/{productId:guid}` — `Commands/RemoveCartItem/RemoveCartItemEndpoint`

Shared loading/saving logic lives in `CartEndpointSupport`; the endpoints remain independent slices.

### 3.4 Engagement

| Aggregate | Approved rule |
|---|---|
| `CustomerFavorite : AggregateRoot<FavoriteId>` | Holds `CustomerId`, `CatalogProductId`, `CreatedAt`; created only through the factory; unique `(UserId, ProductId)` index; add is idempotent |
| `ProductComment : AggregateRoot<CommentId>` | Holds `CustomerId`, `CatalogProductId`, display name, text, `CreatedAt`, `IsApproved`; display name and text are required; text is limited to 2000 characters; creation defaults to unapproved |
| Moderation | `Moderate(bool)` is the only approval transition |
| Public read | Only approved comments are returned |
| Admin read | BackOffice sees all comments and can approve/reject |
| Persistence | `EngagementDbContext : EfDbContext, IEngagementDbContext`; schema `Engagement`; tables `CustomerFavorites` and `ProductComments` |
| IDs | Strongly typed and stored as `uniqueidentifier` via value conversions |

**Endpoint composition:**

- Favorites: `/api/wishlist` and `/api/favorites` aliases, each with GET/POST/DELETE; customer-authorized.
- Comments: public GET and customer POST under `/api/products/{productId}/comments`; BackOffice GET/PUT under `/api/admin/comments`.

**Migration decision:** `RichEngagementDomain` renames `Favorites`/`Comments` into the `Engagement` schema as `CustomerFavorites`/`ProductComments`, renames indexes, and recreates primary keys. No business columns are added.

### 3.5 Accounting

| Aggregate/entity | Approved rule |
|---|---|
| `Account : AggregateRoot<AccountId>` | Code and name are required and trimmed; `AccountType` is required; optional `ParentId` is an `AccountId`; accounts start active and can be deactivated |
| `JournalEntry : AggregateRoot<JournalEntryId>` | Date, description, and draft/posted status; only drafts accept lines |
| Journal line | Exactly one side is positive: debit or credit, never both, never zero, never negative |
| Posting | At least one line and total debits must equal total credits; posted entries are immutable |
| `JournalLine : Entity<JournalLineId>` | Holds journal-entry ID, account ID, debit, credit, and optional description |

- Accounting is admin-only at the API boundary.
- Payment channels reference Accounting accounts by `AccountingAccountId`; there is no cross-module FK or navigation.

### 3.6 Payments

Aggregate: `PaymentChannel : AggregateRoot<PaymentChannelId>`.

| Rule | Decision |
|---|---|
| Identity | Strongly typed `PaymentChannelId` |
| Name | Required and trimmed; rename is an explicit behavior |
| Kind | `PaymentChannelKind` enumeration (`OnlineGateway`, `PosCash`, `PosWelfare`) |
| Optional fields | Provider and terminal name are trimmed; blank values become `null` |
| Accounting link | `AccountingAccountId` is required by the API contract/validator and stored as an ID-only reference |
| Lifecycle | New channels are active; `Activate`/`Deactivate` are explicit behaviors |
| Uniqueness | `(Kind, Name)` is unique |
| Authorization | Channel endpoints are BackOffice-only |

### 3.7 Inventory

Aggregate: `PurchaseReceipt : AggregateRoot<PurchaseReceiptId>`.

| Area | Approved rule |
|---|---|
| Creation | Supplier, destination location, invoice number, and purchase time are required |
| Status | `Draft → Received` or `Draft → Cancelled`; received/cancelled receipts are immutable |
| Lines | Draft-only; a product may appear once; all lines must use the same currency |
| Quantity/cost | `InventoryQuantity.Positive` and `Money` enforce positive quantity and valid money |
| Receiving | Requires at least one line; receiving time cannot precede purchase time; sets `ReceivedAt` and `Received` |
| Domain event | Receiving records `PurchaseReceiptReceivedDomainEvent` |
| Stock ledger | `StockLedgerEntry` is immutable; positive quantity is inbound, negative outbound; quantity is always stored as a positive magnitude plus an inbound flag |
| Receiving handler | Loads the receipt with lines, receives it, appends one ledger entry per line in the same unit of work, then saves |

- Inventory uses a local `CatalogProductId`; it does not reference Catalog's domain or persistence.
- `ReceivePurchaseReceipt` was split into `ReceivePurchaseReceiptHandler` and `ReceivePurchaseReceiptEndpoint`.
- Other Inventory operations remain feature-per-operation files and are mapped from `Registration`.

---

## 4. ACL definitions

An ACL exists at every boundary where one model must not leak into another.

| Boundary | Contract / mechanism | Approved rules |
|---|---|---|
| Catalog → Orders | `IProductSnapshotReader` + `CatalogProductSnapshot` in `Shared/Shared/Contracts` | Batch read by product IDs; only published products; returns name, server price, min/increment/max, weight flag, and discount tiers; Orders never touches Catalog `DbContext` or `Product` |
| Catalog → Cart | Same `IProductSnapshotReader` | Cart refreshes every line from the snapshot; client price/name are ignored |
| Shipping → Orders | `IShippingQuoteReader` | Orders asks for a fee using subtotal, zone, method, and optional slot; Shipping validates active records and free-over threshold; Orders does not read Shipping tables |
| Accounting → Payments | `AccountingAccountId` | ID-only reference; no navigation, FK, or Accounting domain type in Payments |
| Payments → Orders | `PaymentChannelId` | Orders stores only the ID; no Payments domain type or validation dependency |
| Catalog → Inventory | Local `CatalogProductId` | Inventory owns its own ID type; no Catalog project reference |
| Identity/Catalog → Engagement | Local `CustomerId`, `CatalogProductId` | Engagement persists IDs; no Identity/Catalog domain or persistence reference |
| Catalog API → Catalog domain | `Enumeration.FromName<SalesUnit/DiscountType/DiscountPolicyKind>` | String request values are converted at the boundary; domain code uses static enumeration instances |
| Storefront → API | Typed HTTP clients (`IProductApiClient`, `ICartApiClient`, `IOrderApiClient`, etc.) and DTO records | No backend domain types; order lines carry only `ProductId` and `Quantity`; cart identity is sent via `X-Cart-Id` |
| BackOffice → API | `*ApiClient` classes and host DTOs | No backend domain types; order creation also sends only product ID and quantity; responses are mapped into admin view models |
| API composition root → modules | Registration methods only | API wires connection strings and module registrations; it does not implement module business rules |

**Order-pricing ACL, explicitly:** the client may send `ProductId` and `Quantity`; it may not supply a trusted `ProductName`, `UnitPrice`, or discount. Any such values are resolved from the Catalog snapshot.

---

## 5. Module composition rules

### 5.1 Project layout

Each bounded context follows this shape:

```text
Services/<Module>/<Module>/
  Domain/
    <Aggregate>/
      <Aggregate>.cs
      Entities/
      Enumerations/
      ValueObjects/
      StronglyTypeds/
      Events/
  Features/
    <Area>/
      Commands/<Operation>/
      Queries/<Operation>/
  Persistence/
    <Module>DbContext.cs
    I<Module>DbContext.cs
    Configurations/
    Migrations/
  Registration.cs
```

### 5.2 Project references

- Every service project references `Shared/Shared` only.
- Service projects do **not** reference other service projects.
- Cross-module contracts live in `Shared/Shared/Contracts` and are implemented by the producing module.
- `Presentations/Api` references all services and is the composition root.
- `Shared/Storefront` does not reference Shared backend, EF, or any host; WebApp and BackOffice do not reference each other.
- `Tests/Storefront.Tests` verifies this boundary.

### 5.3 Registration pattern

Every module exposes the same three-part composition surface:

```csharp
services.Add<Module>Persistence(options => options.UseSqlServer(connectionString));
services.Add<Module>Features();      // when the module has validators or readers
endpoints.Map<Module>Endpoints();    // mapped from the API composition root
```

- Persistence registration adds the module `DbContext` and its context contract.
- Feature registration adds FluentValidation validators and any module-owned public contract readers.
- Endpoint registration groups all module routes behind the correct authorization policy.
- The API composition root owns connection-string lookup and registration order; no module registers global exception handling, Serilog, CORS, or authentication itself.

### 5.4 Endpoint and handler rules

- Minimal APIs with static handlers; no controllers, no MediatR.
- Each operation has its own endpoint class and route mapping.
- Commands mutate through aggregates and call `SaveChangesAsync`.
- Queries use `IReadDbContext.Query<T>()` and project directly to DTOs; they do not hydrate aggregates for display.
- `ValidationEndpointFilter<TRequest>` performs request-shape validation with FluentValidation.
- Authorization is applied at the endpoint/group level:
  - customer commerce: `Customer` or `CustomerOrBackOffice`
  - administration: `BackOffice`
  - public reads: anonymous
- Handlers receive `CancellationToken` and pass it to EF/HTTP calls.

### 5.5 Transaction and consistency rules

- One module operation uses one module `DbContext` and one local unit of work.
- Cross-module reads go through contracts; cross-module writes are not performed in the same transaction.
- No distributed transaction, outbox, event bus, or saga was approved for this scope.
- Idempotency and unique indexes are used where duplicate requests are a real concern (Orders).

### 5.6 UI composition rules

- Generic UI primitives live in `Shared/Storefront/Components/UI` (`SfButton`, `SfLink`, `SfSelect`, `SfTextField`, `SfImage`, `SfDrawer`, `SfBadge`, `SfSkeleton`, `SfAlert`, `SfIcons`, and related controls).
- Store components live in `Shared/Storefront/Components/Store` and must consume those primitives. `Components/Store/_Imports.razor` imports `OnlineShop.Storefront.Components.UI`; do not duplicate raw controls when a primitive exists.
- Examples in the approved implementation: `ProductCard` uses `SfLink`/`SfImage`/`SfBadge`/`SfButton`/`SfIcons`; `ProductFilters` uses `SfButton`/`SfDrawer`/`SfSelect`; `CartItem` uses `SfImage`/`SfButton`; `AdBanner` and `AdvertisingSlider` use `SfImage` for media.
- Store-specific state and behavior remain in Store services/components; UI primitives stay stateless and host-agnostic.
- Storefront state services are the only place that coordinate cart/order calls.
- Cart and checkout mutations are serialized through a `SemaphoreSlim` gate.
- Server responses are authoritative for totals.
- A `409` on cart mutation triggers one server re-read and retry.
- Demo clients remain host-owned; Storefront contains no host routes or demo provider.
- Personal data and tokens are not persisted in browser storage.

---

## 6. Endpoint slice map

| Module | Method | Route | Slice |
|---|---|---|---|
| Catalog | GET | `/api/catalog/products` | `GetProducts` public query |
| Catalog | GET | `/api/catalog/products/{productId:guid}` | `GetProduct` public query |
| Catalog | GET | `/api/catalog/categories` | `GetCategories` public query |
| Catalog | POST/PUT/PATCH/DELETE | `/api/catalog/products...` | Product command slices (create, details, price, policy, image, discount, publish/archive, bundle, tags, related) |
| Orders | POST | `/api/orders` | `CreateOrder` |
| Orders | GET | `/api/orders` | `GetOrders` |
| Orders | PUT | `/api/orders/{orderId:guid}/status` | `ChangeOrderStatus` |
| Cart | GET | `/api/cart` | `GetCart` |
| Cart | POST | `/api/cart/items` | `AddCartItem` |
| Cart | PUT | `/api/cart/items/{productId:guid}` | `SetCartItemQuantity` |
| Cart | DELETE | `/api/cart/items/{productId:guid}` | `RemoveCartItem` |
| Engagement | GET/POST/DELETE | `/api/wishlist` and `/api/favorites` | Favorite slices |
| Engagement | GET/POST | `/api/products/{productId:guid}/comments` | Public/comment slices |
| Engagement | GET/PUT | `/api/admin/comments` | Admin list/moderation slices |
| Payments | GET/POST | `/api/payments/channels` | `GetPaymentChannels`, `CreatePaymentChannel` |
| Accounting | GET/POST | `/api/accounting/accounts` | `GetAccounts`, `CreateAccount` |
| Accounting | POST | `/api/accounting/journal-entries` | `CreateJournalEntry` |
| Accounting | GET | `/api/accounting/trial-balance` | `GetTrialBalance` |
| Inventory | POST/GET | `/api/inventory/locations` | Location slices |
| Inventory | POST/GET | `/api/inventory/suppliers` | Supplier slices |
| Inventory | POST | `/api/inventory/purchase-receipts` | `CreatePurchaseReceipt` |
| Inventory | POST | `/api/inventory/purchase-receipts/{receiptId:guid}/lines` | `AddPurchaseReceiptLine` |
| Inventory | POST | `/api/inventory/purchase-receipts/{receiptId:guid}/receive` | `ReceivePurchaseReceiptHandler` |
| Inventory | GET | `/api/inventory/balances` | `GetStockBalances` |
| Inventory | GET | `/api/inventory/ledger` | `GetStockLedger` |

---

## 7. Persistence and migration decisions

- EF Core remains the persistence mechanism; SQL Server provider is used by module projects with `PrivateAssets=all`.
- Each module owns its `DbContext`, EF configurations, and migrations under its own `Persistence` folder; Catalog migrations stay in `Services/Catalog/Catalog/Persistence/Migrations`. There is no custom design-time DbContext factory.
- Strongly typed IDs are mapped with value conversions; `ValueGeneratedNever()` is used where the domain generates IDs.
- Owned value objects (money, quantity, pricing policies, tiers, tags, slugs, icons) have no `DbSet`.
- Identity-bearing entities (aggregate roots and child entities) are exposed as `DbSet`s for EF mapping/querying.
- Module contexts apply configurations from their own assembly (`ApplyConfigurationsFromAssembly`).
- Module schemas are explicit, e.g. `Engagement.CustomerFavorites` and `Engagement.ProductComments`.
- Unique indexes are part of the domain contract where mentioned:
  - Orders: idempotency key
  - Engagement: customer + product favorite
  - Payments: kind + name
  - Accounting: account code
  - Catalog: category code/slug and product-related constraints
- No cross-module foreign keys or navigations were introduced.
- `has-pending-model-changes` was used during implementation to verify Orders, Cart, Accounting, Payments, and Engagement models against their migrations.

---

## 8. Tests and guardrails

Focused domain tests live in `Tests/Domain.Tests` and reference the service projects through `InternalsVisibleTo("OnlineShop.Domain.Tests")`.

Current verification: **28 passed, 0 failed** (run on 2026-11-11).

Covered invariants include:

- type-aware `ValueObject` equality;
- bundle must have at least one component;
- duplicate order product rejection and illegal status transitions;
- order payment lifecycle: pending payment, expiry guards, paid/refund transitions;
- cart weight-based minimum/increment/maximum, server pricing, and discount totals;
- journal entry must balance before posting;
- payment channel requires a valid name/account contract;
- comment rejects empty text;
- domain event dispatcher invokes registered handlers;
- weight quantity policy and currency behavior.

**Guardrail:** build the smallest relevant project/test first. The full solution build is not required for documentation-only changes.

---

## 9. Explicitly rejected / out of scope

- No MediatR, `IRequest`, pipeline behaviors, or mediator clone.
- No generic repository over EF Core.
- No outbox, event bus, saga, or distributed workflow.
- No client-trusted order price, product name, or discount.
- No string discriminator logic inside domain code.
- No cross-module domain/persistence project references.
- No shared database transaction spanning bounded contexts.
- No UI host types inside `Shared/Storefront`.

---

## 10. One-line state summary

The solution is organized as a modular monolith of independently persisted bounded contexts. Catalog supplies server-authoritative product snapshots through contracts; Orders and Cart own their pricing and quantity invariants; Engagement, Accounting, Payments, and Inventory follow aggregate-first slices with strongly typed IDs; domain events dispatch locally after commit; and all cross-module integration is contract- or ID-based.
