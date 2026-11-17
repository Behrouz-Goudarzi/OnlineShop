#### BackOffice (پنل مدیریت)
صفحات: Dashboard, Products, Orders, Customers, Inventory, Reports, Settings, Advertising, Content, Components, Accounting, Shipping.
- **BackOfficeDemoStore** است (in-memory، در reload پاک می‌شود، API واقعی نشده است).
- صفحهٔ Products به `CatalogApiClient` واقعی متصل است.
- صفحهٔ Inventory به `InventoryApiClient` واقعی متصل است.
- صفحهٔ Orders به `OrdersApiClient` واقعی متصل است.
- صفحهٔ Accounting به `AccountingApiClient` واقعی متصل است.

### ۱۰.۲ صفحات BackOffice (Admin)
| صفحه | نقش مجاز | توضیح | وضعیت |
|---|---|---|---|
| Dashboard | BackOffice | KPIها، نمودارها | DemoStore (in-memory) |
| Products | BackOffice | CRUD محصول، قیمت، تصویر، تاریخچه | Implemented (API واقعی) |
| Orders | BackOffice | تغییر وضعیت سفارش | Implemented (API واقعی) |
| Customers | BackOffice | لیست کاربران | DemoStore |
| Inventory | BackOffice | محل، تأمین‌کننده، رسید، ledger | Implemented (API واقعی) |
| Reports | BackOffice | گزارش‌ها | DemoStore |
| Settings | BackOffice | تنظیمات سایت | Implemented (API واقعی) |
| Advertising | BackOffice | کمپین، политика | Implemented (API واقعی) |
| Content | BackOffice | صفحات CMS | Implemented (API واقعی) |
| Accounting | BackOffice | حساب، سند، تراز آزمایشی | Implemented (API واقعی) |
| Shipping | BackOffice | روش، منطقه، بازه | Implemented (API واقعی) |
| Components | BackOffice | نمایش گالeria UI | Demo |
