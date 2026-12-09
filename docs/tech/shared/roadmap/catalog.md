### عنوان: [نوع: ماژول] انتقال `Catalog` به Vertical Slice Architecture

**Labels:** `refactor`, `module:catalog`, `vsa`, `production-safe`  
**Milestone:** `فاز ۲: انتقال ماژول‌های پایه`

#### شرح و زمینه فنی

Featureهای Product، Category، Image، Bundle، Related Product، Price و Discount باید به Sliceهای مستقل منتقل شوند. `CatalogDbContext` تنها مالک جداول Catalog باقی می‌ماند.

`Include()`های مربوط به `Images`، `BundleItems`، `RelatedProducts`، `PriceHistory` و `DiscountPolicies` فقط در همین Context مجاز هستند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Catalog/Catalog/Features/Products/**`
- `Services/Catalog/Catalog/Features/Categories/**`
- `Services/Catalog/Catalog/Registration.cs`
- `Services/Catalog/Catalog/Persistence/CatalogDbContext.cs`
- `Services/Catalog/Catalog/Persistence/Configurations/**`
- `Services/Catalog/Catalog/Domain/**`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- تمام Mappingهای `ToTable(...)` بدون تغییر حفظ می‌شوند.
- روابط داخلی Product با Child Entityها حفظ می‌شوند.
- `ProductId` در سایر ماژول‌ها فقط ID باقی می‌ماند.
- هیچ Join یا Include به Entityهای ماژول دیگر اضافه نمی‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Queryهای Product به Sliceهای `GetProducts` و `GetProduct`.
- [ ] مرحله ۲: انتقال Commandهای Product به Sliceهای مجزا.
- [ ] مرحله ۳: انتقال Categoryها به Sliceهای مستقل.
- [ ] مرحله ۴: انتقال Image، Bundle، Related Product و Discount.
- [ ] مرحله ۵: تزریق مستقیم `CatalogDbContext`.
- [ ] مرحله ۶: حفظ `IProductSnapshotReader` فقط به‌عنوان Contract بین‌ماژولی.
- [ ] مرحله ۷: حذف Registrationهای Featureمحور قدیمی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Catalog/Features/Products/
├── GetProducts/
│   ├── GetProductsEndpoint.cs
│   ├── GetProductsResponse.cs
│   └── GetProductsHandler.cs
├── GetProduct/
│   ├── GetProductEndpoint.cs
│   ├── GetProductResponse.cs
│   └── GetProductHandler.cs
├── CreateProduct/
│   ├── CreateProductEndpoint.cs
│   ├── CreateProductRequest.cs
│   ├── CreateProductHandler.cs
│   └── CreateProductValidator.cs
└── ArchiveProduct/
    ├── ArchiveProductEndpoint.cs
    └── ArchiveProductHandler.cs
```

#### معیارهای پذیرش

- [ ] هر عملیات Catalog در Slice مستقل قرار دارد.
- [ ] تمام Queryها مستقیماً از `CatalogDbContext` استفاده می‌کنند.
- [ ] `IProductSnapshotReader` تنها Contract بین‌ماژولی Catalog است.
- [ ] هیچ Repository یا Mediator اضافه نشده است.

---

## OS-176 — Measure catalog `Count` and `Contains` separately

This is a measurement plan only. It does not authorize changing the endpoint, search contract, schema, or indexes. The public and admin `GetProductsHandler` currently compose a filtered `IQueryable<Product>`, call `CountAsync`, then apply ordering, `Skip`/`Take`, and a DTO projection. When `Search` is non-empty, both paths normalize it with `PersianText.ForSearch` and filter with `Name.Contains(search) || Description.Contains(search)`. The count therefore includes the search predicate, while the page query executes that predicate again for the selected page.

### Repeatable synthetic fixture

- Run against a disposable SQL Server database created by the integration-test host: Windows LocalDB by default, or the existing disposable SQL Server test container when `ONLINESHOP_TEST_SQL` is configured. Never point the harness at a shared or production database.
- Seed published products only, with deterministic IDs derived from a fixed namespace and row number. Use fixed names, descriptions, status, sales unit, and prices; do not use random text or timestamps in searchable fields.
- Run separate catalog sizes of 1,000, 10,000, and 50,000 products. Keep all non-search filters constant and record the exact generated dataset size.
- For each size, create deterministic search selectivity cohorts: no match, approximately 1%, 10%, and 50% of products matching. Place the fixed search token in the name for half of the matching cohort and in the description for the other half. Derive cohort membership from the row number so reruns produce the same data.
- Record the seed version, product count, matching row count, SQL Server version, database compatibility level, connection mode, build SHA, and test command with every result.

### Measurements

Measure the actual SQL Server queries separately, using the same predicates and ordering as `GetProductsHandler`:

1. **Count without search:** apply the same status and other fixed filters, omit `Search`, and execute `CountAsync`. This is the count baseline.
2. **Count with search:** apply `PersianText.ForSearch` and the current `Name.Contains(...) || Description.Contains(...)` predicate, then execute `CountAsync`. Comparing this with measurement 1 shows the additional cost of the search predicate in the count path.
3. **Search page query:** apply the same search predicate, the endpoint's current ordering, `Skip`/`Take`, and the real projection, then materialize the page. This records the separate result-page cost rather than treating Count as a proxy for the endpoint's second query.

For each query and cohort, run one unrecorded warm-up followed by 30 measured executions, repeated in three independent runs against the same seeded database. Capture elapsed time per execution and report median and p95. Capture SQL Server logical reads, CPU and elapsed time with `SET STATISTICS IO, TIME ON` (or an equivalent command interceptor that enables these options on the same connection). Save the executed SQL and the actual execution plan for each representative query; `ToQueryString()` alone is not execution evidence. Ensure the profiler confirms the commands ran on SQL Server and that no result was evaluated through LINQ-to-Objects.

### Offline invocation and evidence

After dependencies are already restored, run the focused integration measurement with `dotnet test Tests/Integration.Tests/Integration.Tests.csproj --no-restore --filter FullyQualifiedName~CatalogQueryCostProfileTests --logger "console;verbosity=detailed"`. The harness must use the existing integration host's disposable LocalDB path, or a locally running disposable SQL Server provided through `ONLINESHOP_TEST_SQL`; it must fail closed if the resolved target is not the disposable test database. No public API, remote production service, or production credentials are part of this experiment.

Keep raw per-run measurements, generated SQL, execution plans, and the summary together as test artifacts. Report count-only, count-with-search, and search-page figures separately for every data size and selectivity cohort. The fixture results describe this query shape under the recorded local environment; they are not a public-catalog benchmark or a production performance guarantee.

### Decision rule for a later optimization task

Do not select an optimization from one elapsed-time sample. First check that the difference repeats across all three runs and compare the median/p95, CPU, and logical-read trend as data size and match selectivity change. Identify the dominant query component from its actual plan and resource measurements: for example, a scan/residual predicate in the `Contains` path, or a count plan whose cost dominates the page query. Only propose a narrowly targeted follow-up when the measured component is consistently dominant and the actual plan explains the cost; include the before measurements and the expected query/plan change. If measurements are noisy, contradictory, or do not identify a dominant component, record that result and make no optimization recommendation. Any endpoint behavior, search semantics, schema, or index change requires a separate approved mission.

---
