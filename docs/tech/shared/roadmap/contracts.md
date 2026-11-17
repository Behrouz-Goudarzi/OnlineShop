### عنوان: [نوع: زیرساخت] تعریف Contractهای strongly typed برای ارتباط بین ماژول‌ها

**Labels:** `refactor`, `module:contracts`, `vsa`, `production-safe`  
**Milestone:** `فاز ۶: Composition Root`

#### شرح و زمینه فنی

ارتباط بین ماژول‌ها باید با Contract محدود و هدفمند انجام شود. Contract نباید Entity یا `DbContext` برگرداند و باید فقط Snapshot، Result یا عملیات مورد نیاز را ارائه کند.

Contractهای پیشنهادی شامل `IProductSnapshotReader`، `IShippingQuoteService`، `IPaymentChannelValidator` و `IAccountingAccountLookup` هستند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Shared/Shared/Contracts/CatalogProductSnapshot.cs`
- `Services/Cart/Cart/Registration.cs`
- `Services/Orders/Orders/Registration.cs`
- `Services/Shipping/Shipping/Registration.cs`
- `Services/Payments/Payments/Registration.cs`
- `Services/Accounting/Accounting/Registration.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- Contractها هیچ تغییری در Schema ایجاد نمی‌کنند.
- پیاده‌ساز هر Contract فقط Context ماژول مالک خود را مصرف می‌کند.
- Entityهای EF از مرز ماژول عبور نمی‌کنند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: محدودکردن `IProductSnapshotReader` به Snapshot.
- [ ] مرحله ۲: تعریف Contract برای Shipping Quote.
- [ ] مرحله ۳: تعریف Contract برای Payment و Accounting.
- [ ] مرحله ۴: ثبت پیاده‌سازها در DI.
- [ ] مرحله ۵: حذف Reference مستقیم به پروژه مالک داده از Handlerها.
- [ ] مرحله ۶: جلوگیری از عبور Entity و `DbContext` از Contractها.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Shared/Contracts/
├── CatalogProductSnapshot.cs
├── ShippingQuote.cs
├── PaymentChannelReference.cs
└── AccountingAccountReference.cs
```

#### معیارهای پذیرش

- [ ] هیچ Contractای Entity یا `DbContext` برنمی‌گرداند.
- [ ] ارتباط بین ماژول‌ها با Interfaceهای strongly typed انجام می‌شود.
- [ ] Cross-module `Include()` و EF Join وجود ندارد.
- [ ] Dependency Graph ماژول‌ها یک‌طرفه و قابل کنترل است.

---
