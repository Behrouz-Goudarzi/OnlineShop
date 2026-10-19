# UI feature audit

## User

بررسی کن کل پروژه ها رو فیچری جا مونده یا نه تو UI `Presentations/BackOffice` و `Presentations/WebApp/WebApp.csproj`

## Assistant

Backend featureها، endpointها، clientها، routeها، navigation و صفحات دو میزبان به‌صورت استاتیک تطبیق داده شدند؛ در این مرحله کدی تغییر نکرد و تستی اجرا نشد.

## نتیجه

مهم‌ترین شکاف‌ها: نبود authorization روی بسیاری از commandهای مدیریتی، mismatch متد تغییر قیمت، mismatch قرارداد checkout با Orders، صفحات Customers/Dashboard/Reports نمایشی، ناقص بودن lifecycle و placement در Content، نبود UI فهرست مقالات، endpointهای Promotions/Address/Delivery بدون backend، نبود پرداخت واقعی، renderer امن Content، mismatch مدل Category و ناقص بودن profile DisplayName. پوشش Catalog read، Cart، Engagement و Advertising مناسب است.
