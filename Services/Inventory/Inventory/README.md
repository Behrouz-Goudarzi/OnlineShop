# OnlineShop.Services.Inventory

Inventory is a bounded context separate from Catalog. Catalog owns product
definition; Inventory owns where, from whom, at what cost, and in what quantity a
catalog product is held or moved.

## Domain model

- `StockLocation`: retail store, home warehouse, or future warehouse.
- `Supplier`: wholesaler, manufacturer, or distributor.
- `PurchaseReceipt`: supplier invoice and goods-receipt workflow.
- `StockLedgerEntry`: immutable inbound/outbound stock movement for purchasing,
  physical retail sales, transfers, and adjustments.
- `CatalogProductId`: external product reference kept locally so Inventory does
  not reference the Catalog assembly.

## Design decisions

- Quantities are decimal in the product base unit (piece or gram), supporting
  both weighted and unit products.
- Cost uses `Money` and is recorded on purchase receipt lines.
- A purchase receipt remains draft until received; receipt raises a domain event
  that an application handler can translate into inbound ledger entries.
- Retail sale and transfer integrations are future application features; no POS
  or Catalog coupling is added here.

## Persistence

`AddInventoryPersistence` registers `InventoryDbContext`. Migration `InitialInventory`
is applied to the `OnlineShopInventory` LocalDB database. EF commands are documented
in [`Persistence/DATABASE-MIGRATIONS.md`](Persistence/DATABASE-MIGRATIONS.md).
