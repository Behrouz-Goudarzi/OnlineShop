### عنوان: [نوع: ماژول] انتقال `Content`، `Advertising` و `Engagement` با قطع وابستگی مدل‌ها

**Labels:** `refactor`, `module:content-advertising-engagement`, `vsa`, `production-safe`  
**Milestone:** `فاز ۳: انتقال ماژول‌های تجاری`

#### شرح و زمینه فنی

`ContentPage.ProductId`، `Campaign.ProductId`، `Campaign.ContentPageId`، `CustomerId` و `CatalogProductId` فقط ID باقی می‌مانند. این ماژول‌ها نباید `CatalogDbContext` یا `IdentityDbContext` را Query کنند.

Endpointهای تجمیعی `Content`، `Advertising`، `Favorites` و `Comments` به Sliceهای کوچک و مستقل منتقل می‌شوند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Content/Content/Features/**`
- `Services/Content/Content/Domain/ContentPage.cs`
- `Services/Content/Content/Persistence/ContentDbContext.cs`
- `Services/Advertising/Advertising/Features/AdvertisingEndpoints.cs`
- `Services/Advertising/Advertising/Domain/Campaign.cs`
- `Services/Engagement/Engagement/Features/Favorites/FavoriteEndpoints.cs`
- `Services/Engagement/Engagement/Features/Comments/CommentEndpoints.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- ستون‌های `ProductId` و `ContentPageId` تغییر نمی‌کنند.
- Foreign Keyهای فیزیکی حذف نمی‌شوند.
- هیچ Navigation Property بین Content، Advertising، Engagement و Catalog ایجاد نمی‌شود.
- جداول و Schemaهای فعلی با `.ToTable(...)` حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد Sliceهای Page شامل Create، Update، Publish، Archive و Get.
- [ ] مرحله ۲: ایجاد Sliceهای Campaign شامل Create، Activate، Pause و Archive.
- [ ] مرحله ۳: ایجاد Sliceهای Favorite شامل List، Add و Remove.
- [ ] مرحله ۴: ایجاد Sliceهای Comment شامل List، Add و Moderate.
- [ ] مرحله ۵: تزریق مستقیم Context اختصاصی هر ماژول.
- [ ] مرحله ۶: حذف Cross-context Query و جایگزینی آن با Contract در صورت نیاز.
- [ ] مرحله ۷: حذف فایل‌های Endpoint تجمیعی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Advertising/Features/Campaigns/ActivateCampaign/
├── ActivateCampaignEndpoint.cs
├── ActivateCampaignHandler.cs
└── ActivateCampaignResponse.cs
```

#### معیارهای پذیرش

- [ ] این ماژول‌ها به `ApplicationUser` یا Product Entity وابسته نیستند.
- [ ] تمام عملیات در Slice مستقل قرار دارند.
- [ ] شناسه‌های بین‌ماژولی Primitive یا Strongly Typed باقی مانده‌اند.
- [ ] هیچ Cross-context Include یا Join وجود ندارد.

---
