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
