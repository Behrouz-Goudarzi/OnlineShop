### ۴.۷ مدل داده (استخراج‌شده از Migrationها)
هر سرویس دیتابیس جداگانه SQL Server دارد. Schemaها:

**Catalog**: Products, ProductImages, ProductBundleItems, ProductPriceHistory, ProductDiscountPolicies, ProductQuantityDiscountTiers, ProductTags, RelatedProducts, Categories.
**Inventory**: StockLocations, Suppliers, PurchaseReceipts, PurchaseReceiptLines, StockLedgerEntries.
**Accounting**: Accounts, JournalEntries, JournalLines.
**Orders**: Orders, OrderLines.
**Payments**: PaymentChannels.
**Cart**: Carts, CartLines.
**Identity**: AspNetUsers, AspNetRoles, AspNetUserRoles, RefreshTokens.
**Engagement**: CustomerFavorites, ProductComments.
**Content**: ContentPages.
**Advertising**: Campaigns, AdvertisingPolicies.
**Shipping**: ShippingMethods, ShippingZones, DeliverySlots.
**SiteSettings**: SiteSettings.

دقت اعشاری: قیمت 18,4 (Catalog) و 18,2 (Orders/Accounting). Quantity 18,4.

## فصل ۹: مدل دامنه و مدل داده (Domain & Data Model)

### ۹.۱ واژه‌نامه دامنه
مشاهده فایل `DOMAIN-GLOSSARY-fa-IR.md`.

### ۹.۲ موجودیت‌های اصلی (Entities & Aggregates)

| موجودیت | سرویس | نوع | هویت | ویژگی‌های اصلی |
|---|---|---|---|---|
| Product | Catalog | AggregateRoot | ProductId (Guid) | Name, Description, PricingPolicy, CategoryId, Status, PriceHistory |
| Category | Catalog | AggregateRoot | CategoryId (Guid) | Name, Slug, Icon, Image, ParentId, IsActive |
| ProductImage | Catalog | Entity | ProductImageId | Url, AltText, DisplayOrder, IsDefault |
| BundleItem | Catalog | Entity | Guid | ProductId, Quantity |
| ProductPriceHistory | Catalog | Entity | ProductPriceHistoryId | SalesUnit, PricePerUnit, EffectiveFrom, EffectiveTo, Reason |
| DiscountPolicy | Catalog | Entity | DiscountPolicyId | Name, Kind, Type, Value, MinQty, StartsAt, EndsAt, Priority, IsStackable |
| QuantityDiscountTier | Catalog | ValueObject | — | MinimumQuantity, Percentage |
| QuantityPricingPolicy | Catalog | ValueObject | — | SalesUnit, PricePerUnit, MinQty, Increment, Tiers |
| WeightQuantity | Catalog | ValueObject | — | Grams |
| StockLedgerEntry | Inventory | Entity | StockLedgerEntryId | ProductId, LocationId, SignedQty, Kind, OccurredAt, Reference |
| StockLocation | Inventory | AggregateRoot | StockLocationId | Name, Kind, Address, IsActive |
| Supplier | Inventory | AggregateRoot | SupplierId | Name, Kind, Phone, Notes, IsActive |
| PurchaseReceipt | Inventory | AggregateRoot | PurchaseReceiptId | SupplierId, LocationId, InvoiceNumber, Status, Lines |
| PurchaseReceiptLine | Inventory | Entity | Guid | ProductId, Quantity, UnitCost (Money) |
| InventoryQuantity | Inventory | ValueObject | — | Value |
| Money | Inventory | ValueObject | — | Amount, Currency (ISO4217) |
| Order | Orders | AggregateRoot | OrderId | CustomerId, CustomerName, Status, PaymentChannelId, Shipping*, Total |
| OrderLine | Orders | Entity | OrderLineId | ProductId, ProductName, UnitPrice, Quantity, DiscountPercent |
| PaymentChannel | Payments | AggregateRoot | PaymentChannelId | Name, Kind, Provider, TerminalName, AccountingAccountId |
| Cart | Cart | AggregateRoot | CartId | Currency="USD", Lines |
| CartLine | Cart | Entity | CartLineId | ProductId, Name, Price, Qty(int), ByWeight, Min/Max/Inc, Discount |
| Account | Accounting | AggregateRoot | AccountId | Code, Name, Type, ParentId, IsActive |
| JournalEntry | Accounting | AggregateRoot | JournalEntryId | Date, Description, Status, Lines |
| JournalLine | Accounting | Entity | JournalLineId | AccountId, Debit, Credit |
| ApplicationUser | Identity | — | Guid | Email, DisplayName, IsActive, Roles |
| ContentPage | Content | AggregateRoot | ContentPageId | Title, Slug, Body, SEO, Placement, Status, PublishedAt |
| Campaign | Advertising | — | Guid | Name, Placement, StartAt, EndAt, Priority, MaxImpressions, MaxClicks |
| ShippingMethod | Shipping | — | Guid | Name, DeliveryType, BaseFee, FreeOverAmount, EstimatedDays |
| ShippingZone | Shipping | — | Guid | Name, Province, City |
| DeliverySlot | Shipping | — | Guid | Name, DayOfWeek, Start, End, Capacity |
| SiteSetting | SiteSettings | Singleton | Guid (fixed) | SiteName, SEO, Social, Maintenance, Scripts |

### ۹.۳ روابط و 하나가یت (Uniqueness)
- Product ← CategoryId (بدون FKreal، منطقی) — **نکته: Comment در کد می‌گوید "deliberately no navigation or database FK coupling"**.
- Product ← ProductImage (1:N, Cascade).
- Product ← BundleItem, PriceHistory, DiscountPolicy, RelatedProduct, Tags (1:N, Cascade).
- StockLedgerEntry ← ProductId, LocationId (بدون FKreal به Catalog/Inventory Cross-service).
- PurchaseReceipt ← SupplierId, DestinationLocationId.
- PurchaseReceiptLine ← PurchaseReceiptId (Cascade).
- Order ← PaymentChannelId (FK به Payments).
- OrderLine ← OrderId (Cascade).
- JournalLine ← JournalEntryId (Cascade).
- Account.Code Unique.
- ProductTag (ProductId, Value) Unique.
- RelatedProduct (ProductId, ProductId, Kind) Unique.

### ۹.۴ چرخه عمر مهم (State Machines)

#### ProductStatus
```
Draft --(Publish)--> Published --(Archive)--> Archived
  ^                                            |
  |--------------------------------------------+ (Archived cannot be Published)
```

#### PurchaseReceiptStatus
```
Draft --(Receive)--> Received
Draft --(Cancel)--> Cancelled
(Received and Cancelled are terminal)
```

#### PublicationStatus (Content)
```
Draft --(Publish)--> Published --(Archive)--> Archived
Draft <--(Unpublish)-- Published
```

#### JournalEntryStatus
```
Draft --(Post)--> Posted
(Posted is terminal for editing)
```

### ۹.۵ قيود داده (Data Constraints)
- قیمت: Precision 18,4 (Catalog), 18,2 (Orders/Accounting).
- Quantity: Precision 18,4 (Inventory/OrderLine), int (CartLine).
- Money: ISO4217 3 کاراکتر، ۴ رقم اعشار، منفی مجاز نیست.
- Product.Name: MaxLength 200.
- Category.Name: MaxLength 160.
- Slug: فقط letter/digit/-/_/، طول ۱-۱۶۰.
- JournalEntry: Debit==Credit در Post.

### ۹.۶ مالکیت داده و مرز تراکنشی
هر سرویس مالک دیتابیس خودش است. **بدون Transaction trسوز Cross-service**. `CatalogProductId` در Inventory/Orders مرجع λοجیکی است بدون Foreign Key واقعی (که Risk dangling reference ایجاد می‌کند).

### ۹.۷ نمودار Conceptual
مشاهده فایل `docs/business/diagrams/product-domain.mmd`.

> محدوده: این فایل فقط دامنه **Catalog** را پوشش می‌دهد. نمودارهای Inventory، Orders و Accounting در فایل‌های دیگر همین پوشه‌اند (`inventory-ledger.mmd`، `order-flow.mmd`، `order-state.mmd`، `accounting-double-entry.mmd`). Cart و Payments هنوز نمودار جداگانه ندارند.

---
