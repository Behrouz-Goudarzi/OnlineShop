### عنوان: [نوع: زیرساخت] انتقال کامل Endpointها به ساختار Feature Collocation

**Labels:** `refactor`, `module:all`, `vsa`, `production-safe`  
**Milestone:** `فاز ۶: Composition Root`

#### شرح و زمینه فنی

تمام DTOها، Handlerها، Validatorها و Endpointهای هر عملیات باید در یک پوشه Feature قرار گیرند. فایل‌های تجمیعی مانند `AdvertisingEndpoints.cs` و `AuthEndpoints.cs` حذف یا به Sliceهای کوچک تقسیم می‌شوند.

Minimal API Endpoint فقط مسئول Binding، Authorization و فراخوانی Handler همان Slice خواهد بود.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/*/*/Features/**/*Endpoints.cs`
- `Services/*/*/Features/**/*Contracts.cs`
- `Services/*/*/Registration.cs`
- `Shared/Shared/Seedwork/Web/ValidationEndpointFilter.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- این تغییر فقط سازمان‌دهی کد و مسیر اجرای Application است.
- هیچ Mapping، جدول یا Constraint تغییر نمی‌کند.
- Routeهای عمومی در صورت نیاز با Compatibility حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد ساختار `Features/[FeatureName]/`.
- [ ] مرحله ۲: انتقال Request و Response به Slice مربوط.
- [ ] مرحله ۳: انتقال Validator به همان Slice.
- [ ] مرحله ۴: انتقال منطق EF به Handler همان Feature.
- [ ] مرحله ۵: حفظ Authorization Policyهای فعلی.
- [ ] مرحله ۶: حذف فایل‌های Endpoint تجمیعی.
- [ ] مرحله ۷: جلوگیری از ایجاد فایل‌های Feature چندمنظوره جدید.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/[ModuleName]/Features/[FeatureName]/
├── [Feature]Endpoint.cs
├── [Feature]Request.cs
├── [Feature]Response.cs
├── [Feature]Handler.cs
└── [Feature]Validator.cs
```

#### معیارهای پذیرش

- [ ] هر Feature تمام اجزای خود را در یک پوشه دارد.
- [ ] هیچ فایل Endpoint چندمنظوره بزرگ باقی نمانده است.
- [ ] Endpointها به Mediator یا Service Locator وابسته نیستند.
- [ ] هر Handler فقط Context و Contractهای مورد نیاز خود را دریافت می‌کند.

---
