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
