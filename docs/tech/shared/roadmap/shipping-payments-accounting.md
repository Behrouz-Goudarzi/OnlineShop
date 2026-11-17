### عنوان: [نوع: ماژول] انتقال `Shipping`، `Payments` و `Accounting` با حفظ شناسه‌های Cross-Module

**Labels:** `refactor`, `module:shipping-payments-accounting`, `vsa`, `production-safe`  
**Milestone:** `فاز ۴: عملیات خرید`

#### شرح و زمینه فنی

فایل `ShippingEndpoints.cs` به Sliceهای Methods، Zones، DeliverySlots و Quotes تقسیم شد. `PaymentChannel.AccountingAccountId` فقط ID باقی بماند و Payments هرگز `AccountingDbContext` را دریافت نکند.

برای ارتباط بین Orders و Shipping، سرویس strongly typed مانند `IShippingQuoteService` تعریف شود. اعتبارسنجی حسابداری و Payment نیز از طریق Contract انجام شود، نه EF Join.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Shipping/Shipping/Features/{Methods,Zones,DeliverySlots,Quotes}/**`
- `Services/Shipping/Shipping/Persistence/ShippingDbContext.cs`
- `Services/Payments/Payments/Features/Channels/**`
- `Services/Payments/Payments/Domain/Channels/PaymentChannel.cs`
- `Services/Accounting/Accounting/Features/**`
- `Services/Orders/Orders/Domain/Orders/Order.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جدول‌ها و ستون‌های Shipping، Payments و Accounting بدون تغییر باقی می‌مانند.
- `ShippingMethodId`، `ShippingZoneId` و `AccountingAccountId` فقط ID هستند.
- هیچ Navigation Property بین این ماژول‌ها اضافه نمی‌شود.
- Foreign Keyهای فیزیکی موجود حذف یا اصلاح نمی‌شوند.

#### مراحل پیاده‌سازی فنی

- [x] مرحله ۱: ایجاد Sliceهای مدیریت Method، Zone و Slot.
- [x] مرحله ۲: ایجاد Slice عمومی `GetShippingQuote`.
- [ ] مرحله ۳: تعریف و ثبت `IShippingQuoteService`.
- [ ] مرحله ۴: انتقال Payment Channel به Sliceهای مستقل.
- [ ] مرحله ۵: انتقال Account و Journal Entry به Sliceهای مستقل.
- [ ] مرحله ۶: جایگزینی دسترسی مستقیم Cross-context با Contract.
- [ ] مرحله ۷: تزریق مستقیم Context اختصاصی در Handlerها.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Shipping/Features/Quotes/GetShippingQuote/
├── GetShippingQuoteEndpoint.cs
├── GetShippingQuoteRequest.cs
├── GetShippingQuoteResponse.cs
├── GetShippingQuoteHandler.cs
└── GetShippingQuoteValidator.cs
```

#### معیارهای پذیرش

- [ ] Orders هیچ `ShippingDbContext`ای دریافت نمی‌کند.
- [ ] Payments به Accounting Entity دسترسی مستقیم ندارد.
- [ ] ارتباطات فقط از طریق Contractهای strongly typed انجام می‌شوند.
- [ ] هیچ Cross-context Include یا Join وجود ندارد.

---
