# گزارش‌ها و داشبورد

| فایل | موضوع |
| --- | --- |
| `dashboard/requirements.md` | شاخص‌های فروش، قیف تبدیل، AOV، نرخ خرید مجدد، کالاهای پرفروش، زیان ناشی از ناموجودی، کوهورت، عملکرد کوپن، خروجی CSV |

## وضعیت فعلی کد

- `Presentations/backoffice.react/src/features/reports/ReportsPage.tsx` گزارش را **در مرورگر** از
  `GET /api/orders` با سقف ۵۰۰ سفارش محاسبه می‌کند.
- هیچ endpoint تجمیعی در `Services` وجود ندارد.
- `Presentations/backoffice.react/src/features/home/OverviewPage.tsx` کارت‌های خلاصه را از همان دادهٔ خام می‌سازد.

نتیجه: با رشد تعداد سفارش‌ها، اعداد گزارش نادرست و کند می‌شوند. این ماژول باید سمت سرور محاسبه شود.
