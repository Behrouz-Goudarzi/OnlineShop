### عنوان: [نوع: ماژول] بازطراحی `Orders` به‌عنوان Orchestrator بدون EF Cross-Context

**Labels:** `refactor`, `module:orders`, `vsa`, `production-safe`  
**Milestone:** `فاز ۵: Orchestration سفارش`

#### شرح و زمینه فنی

`Orders` نقطه اتصال Catalog، Identity، Shipping و Payments است. این اتصال باید با Contractهای strongly typed انجام شود. Handler ایجاد سفارش از Product Snapshot، Shipping Quote و اعتبارسنجی Payment استفاده می‌کند و هیچ Entity خارجی را Track نمی‌نماید.

اطلاعات `CustomerName`، `ProductName`، `UnitPrice` و Discount به‌عنوان Snapshot سفارش حفظ می‌شوند تا تغییرات بعدی ماژول‌های دیگر تاریخچه سفارش را تغییر ندهد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Orders/Orders/Features/Orders/**`
- `Services/Orders/Orders/Domain/Orders/**`
- `Services/Orders/Orders/Persistence/OrdersDbContext.cs`
- `Services/Orders/Orders/Persistence/Configurations/OrdersConfiguration.cs`
- `Shared/Shared/Contracts/CatalogProductSnapshot.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جداول `Orders` و `OrderLines` بدون تغییر باقی می‌مانند.
- `CustomerId`، `ProductId`، `PaymentChannelId` و شناسه‌های Shipping فقط ID هستند.
- هیچ Navigation Property به Identity، Catalog، Payments یا Shipping اضافه نمی‌شود.
- Snapshotهای موجود سفارش حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Get Orders به Slice مستقل.
- [ ] مرحله ۲: انتقال Create Order به Handler مستقل.
- [ ] مرحله ۳: انتقال Change Order Status به Slice مستقل.
- [ ] مرحله ۴: تعریف Contractهای Product، Shipping و Payment.
- [ ] مرحله ۵: حذف کامل Cross-context Query.
- [ ] مرحله ۶: تعریف سیاست Idempotency برای ایجاد سفارش.
- [ ] مرحله ۷: حفظ تراکنش فقط در محدوده `OrdersDbContext`.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Orders/Features/Orders/CreateOrder/
├── CreateOrderEndpoint.cs
├── CreateOrderRequest.cs
├── CreateOrderResponse.cs
├── CreateOrderHandler.cs
└── CreateOrderValidator.cs
```

#### معیارهای پذیرش

- [ ] ایجاد سفارش فقط Contractهای strongly typed را مصرف می‌کند.
- [ ] هیچ `Include()` یا Join بین Contextها وجود ندارد.
- [ ] Snapshot اطلاعات محصول و مشتری در سفارش حفظ می‌شود.
- [ ] تغییر وضعیت سفارش مستقل و قابل مدیریت است.
- [ ] درخواست تکراری باعث ایجاد سفارش تکراری نمی‌شود.

---
