## فصل ۱۹: منابع و شواهد

| نوع | مسیر / نام | توضیح |
|---|---|---|
| کد منبع | `Services/Catalog/Catalog/...` | مدل محصول، قیمت، تخفیف، تاریخچه |
| کد منبع | `Services/Inventory/Inventory/...` |导团،ceipt،ledger |
| کد منبع | `Services/Orders/Orders/...` | سفارش، سطر، وضعیت |
| کد منبع | `Services/Payments/Payments/...` | کانال پرداخت (بدون Transaction) |
| کد منبع | `Services/Cart/Cart/...` | سبد، سطر سبد |
| کد منبع | `Services/Accounting/Accounting/...` | حساب، سند، تراز |
| کد منبع | `Services/Identity/Identity/...` | JWT، OTP، نقش |
| کد منبع | `Shared/Shared/Seedwork/...` | Aggregate, Entity, ValueObject, DomainEvent |
| کد منبع | `Shared/Shared/Contracts/CatalogProductSnapshot.cs` | قرارداد سnapshot محصول |
| Migration | `Services/*/Persistence/Migrations/` | Scheme دیتابیس هر سرویس |
| تنظیمات | `Presentations/Api/appsettings.json` | ConnectionStrings، Authentication |
| نمایش | `Presentations/WebApp.React/src/pages/*.tsx` | صفحات فروشگاه |
| نمایش | `Presentations/BackOffice/Pages/*.razor` | صفحات مدیریت |
| UI Library | `Shared/Storefront/Components/...` | Componentهای مشترک |
| Localization | `Shared/Storefront/Application/Localization/StorefrontText.cs` | fa-IR/en |
| Project Context | `.opencode/context/PROJECT.md` | خلاصه تاریخچه توسعه |
| Solution | `OnlineShop.slnx` | نقشه پروژه |

### محدودیت شواهد
- دسترسی به دیتابیس Production وجود ندارد.
- موارد حقوقی/مالیاتی راستی‌آزمایی نشده‌اند.
- برخی صفحات BackOffice DemoStore است (in-memory، غیردائمی).

---
