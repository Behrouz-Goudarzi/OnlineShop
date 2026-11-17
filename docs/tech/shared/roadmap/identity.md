### عنوان: [نوع: ماژول] انتقال `Identity` به ماژول مستقل با حفظ Mapping موجود

**Labels:** `refactor`, `module:identity`, `vsa`, `production-safe`  
**Milestone:** `فاز ۲: انتقال ماژول‌های پایه`

#### شرح و زمینه فنی

`Identity` باید مالک کامل کاربران، نقش‌ها و Refresh Tokenها باشد. `AuthEndpoints.cs` به Sliceهای مستقل برای Register، Login، Refresh Token، OTP و Change Password تقسیم می‌شود.

Navigation Property `RefreshToken.User` داخلی همین ماژول است و می‌تواند باقی بماند؛ اما هیچ ماژول تجاری نباید به `ApplicationUser` یا `IdentityDbContext` Reference مستقیم داشته باشد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Identity/Identity/Features/Auth/AuthEndpoints.cs`
- `Services/Identity/Identity/Persistence/IdentityDbContext.cs`
- `Services/Identity/Identity/Domain/*`
- `Services/Identity/Identity/IdentityRegistration.cs`
- `Presentations/Api/Registration.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- Mapping جداول Identity با نام‌ها و ستون‌های فعلی حفظ می‌شود.
- روابط داخلی `RefreshToken` و `ApplicationUser` بدون تغییر رفتاری باقی می‌مانند.
- هیچ جدول یا Constraint هویتی تغییر نمی‌کند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد Sliceهای `Register`، `Login`، `RefreshToken`، `VerifyOtp` و `ChangePassword`.
- [ ] مرحله ۲: تزریق مستقیم `IdentityDbContext` یا `UserManager` در هر Slice.
- [ ] مرحله ۳: انتقال DTO و Validator کنار همان Feature.
- [ ] مرحله ۴: حذف `AuthEndpoints.cs` تجمیعی.
- [ ] مرحله ۵: محدودسازی دسترسی سایر ماژول‌ها به Claims و Contractهای هویتی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Identity/Features/Auth/
├── Register/
│   ├── RegisterEndpoint.cs
│   ├── RegisterRequest.cs
│   ├── RegisterHandler.cs
│   └── RegisterValidator.cs
├── Login/
│   ├── LoginEndpoint.cs
│   ├── LoginRequest.cs
│   ├── LoginHandler.cs
│   └── LoginValidator.cs
└── RefreshToken/
    ├── RefreshTokenEndpoint.cs
    ├── RefreshTokenRequest.cs
    └── RefreshTokenHandler.cs
```

#### معیارهای پذیرش

- [ ] تمام Endpointهای Identity به Slice مستقل منتقل شده‌اند.
- [ ] هیچ ماژول تجاری به `ApplicationUser` وابسته نیست.
- [ ] Contractهای Login، Refresh و OTP حفظ شده‌اند.
- [ ] هیچ Navigation Property بین Identity و ماژول‌های تجاری ایجاد نشده است.

---
