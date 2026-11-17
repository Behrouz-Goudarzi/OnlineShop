### عنوان: [نوع: زیرساخت] انتشار تدریجی ماژول‌ها با Feature Flag و Rollback بدون تغییر دیتابیس

**Labels:** `refactor`, `module:platform`, `vsa`, `production-safe`  
**Milestone:** `فاز ۷: انتشار تدریجی`

#### شرح و زمینه فنی

مهاجرت باید تدریجی انجام شود. هر Slice جدید پشت Feature Flag یا Compatibility Route قرار گیرد و پس از پایش رفتار عملیاتی، مسیر Legacy حذف شود. Rollback باید فقط با تغییر Routing یا Flag انجام شود و به تغییر دیتابیس نیاز نداشته باشد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Presentations/Api/Registration.cs`
- `Presentations/Api/Program.cs`
- `Presentations/Api/appsettings*.json`
- `src/Infrastructure/FeatureFlags/*` (جدید)
- تمام Featureهای مهاجرت‌یافته

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- هیچ Dual Write کنترل‌نشده‌ای روی جداول انجام نمی‌شود.
- مسیر Legacy و مسیر جدید از Schema موجود استفاده می‌کنند.
- Rollback بدون تغییر Table، Column یا Constraint انجام می‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: تعریف Feature Flag برای هر Slice مهاجرت‌یافته.
- [ ] مرحله ۲: فعال‌سازی تدریجی مسیرهای Read.
- [ ] مرحله ۳: فعال‌سازی تدریجی عملیات Write پس از تأیید رفتار.
- [ ] مرحله ۴: پایش خطا، Latency و مصرف Database.
- [ ] مرحله ۵: حذف مسیر Legacy پس از دوره پایش.
- [ ] مرحله ۶: مستندسازی فرآیند Rollback.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Infrastructure/Release/
├── FeatureFlagOptions.cs
├── ModuleRolloutPolicy.cs
└── CompatibilityRouting.cs
```

#### معیارهای پذیرش

- [ ] هر Slice قابلیت فعال و غیرفعال‌شدن مستقل دارد.
- [ ] Rollback بدون تغییر Schema ممکن است.
- [ ] حذف Legacy فقط پس از تأیید معیارهای عملیاتی انجام می‌شود.
- [ ] انتشار جدید باعث Downtime یا قفل Schema نمی‌شود.

---
