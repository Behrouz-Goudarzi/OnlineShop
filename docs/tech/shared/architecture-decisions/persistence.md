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
