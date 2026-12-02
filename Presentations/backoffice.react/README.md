# پنل مدیریت React (backoffice.react)

نسخهٔ React + TypeScript پنل مدیریت فروشگاه؛ مصرف‌کنندهٔ API موجود `Presentations/Api`.
این پروژه جایگزین پنل Blazor قبلی (`Presentations/BackOffice`) شده است و همان مسیر
استقرار (`Admin.hobootein.ir`) را پر می‌کند.

## وضعیت

دسته‌های ۰ تا ۹ پیاده‌سازی شده‌اند: پایه و احراز هویت، کاتالوگ، سفارش‌ها و
کاربران، انبار، حسابداری و پرداخت، محتوا و تعامل، تبلیغات و تنظیمات، ارسال و
گزارش‌ها، مرجوعی، تخفیف، وفاداری مشتریان و حریم خصوصی. جزئیات هر عملیات API در `FEATURE-CHECKLIST.md` آمده است. هیچ صفحه‌ای دادهٔ
ساختگی نشان نمی‌دهد؛ شاخص‌هایی که API ارائه نمی‌دهد صریح «در دسترس نیست» علامت‌گذاری
شده‌اند.

سفارش‌ها: فهرست صفحه‌بندی‌شده، پنل جزئیات، تغییر وضعیت بر پایهٔ گذارهای مجاز دامنه و
ثبت سفارش کارشناس فروش با `Idempotency-Key`. کاربران از `/api/admin/customers` می‌آیند؛
ایمیل و نشانی‌ها پیش‌فرض ماسک‌اند و آشکارسازی، خروجی و ناشناس‌سازی فقط برای Admin
و با ثبت حسابرسی در دسترس است. مشاهدهٔ نمایشی حساب هم فقط‌خواندنی و کوتاه‌مدت است.

وفاداری: کیف پول با گردش حساب و اصلاح دارای `Idempotency-Key`، صدور و کنترل وضعیت
کارت هدیه، امتیاز و سطح مشتری، گزارش معرفی دوستان و سبدهای رهاشده. همهٔ فهرست‌ها
از API واقعی خوانده می‌شوند و عملیات در حال اجرا در UI غیرفعال می‌شوند.

محتوا: صفحه‌ها و استوری‌ها با پیش‌نمایش Markdown امن، آپلود کاور/رسانه/موسیقی و
فریم‌های ترتیبی. تبلیغات: کمپین جایگاه‌دار با هدف وابسته به جایگاه و سیاست نمایش.
ارسال: روش‌ها، مناطق، بازه‌های تحویل و ماتریس منطقه–روش. گزارش‌ها و نمای کلی فقط از
دادهٔ واقعی سفارش‌ها و کاتالوگ ساخته می‌شوند.

PWA: پوسته و routeهای عمومی پنل cache می‌شوند؛ پاسخ API و دادهٔ خصوصی cache نمی‌شوند.
وضعیت قطع اینترنت و نصب قابل مشاهده است. صندوق فروش صف محلی خود را نگه می‌دارد و
پس از اتصال دوباره برای همگام‌سازی اقدام می‌کند.

## اجرا

```powershell
cd Presentations/backoffice.react
npm install
Copy-Item .env.example .env.local
npm run dev
```

آدرس توسعه: `http://localhost:5174`

`VITE_API_BASE_URL` باید به API اشاره کند (پیش‌فرض: `https://localhost:7126`).
مبدأ توسعهٔ `http://localhost:5174` در `Presentations/Api/appsettings.Development.json`
زیر `Cors:Origins` ثبت شده است.

## ساخت و آزمون

```powershell
npm run typecheck
npm run test
npm run build
npm run preview
```

`npm run build` ابتدا TypeScript را بررسی می‌کند و سپس باندل تولیدی بدون source map می‌سازد.

## ساختار

```text
src/
  api/
    client.ts                 لایهٔ HTTP، خطاها و رفرش یک‌باره
    config.ts                 آدرس API و ریشهٔ منابع
    resources/<resource>/actions/<action>.ts
                              یک فایل برای هر عملیات API
  auth/                       AuthProvider، ذخیرهٔ نشست، نقش‌ها و گاردها
  app/                        پوسته، مسیرها و صفحات موقت
  features/<capability>/      صفحه‌ها و منطق هر قابلیت
  components/ui/              اجزای مشترک
  lib/                        قالب‌بندی، اعتبارسنجی و ظاهر
  styles/                     توکن‌های طراحی و CSS سراسری
```

API به‌صورت `resource -> action` متمرکز است و رابط کاربری feature-first می‌ماند.

## امنیت

- توکن دسترسی فقط در حافظهٔ React نگه داشته می‌شود.
- فقط توکن رفرش در `localStorage` با کلید `onlineshop.backoffice.session` ذخیره می‌شود.
- درخواست محافظت‌شده با هدر `Authorization: Bearer` ارسال می‌شود.
- پاسخ 401 یک‌بار (و فقط یک‌بار هم‌زمان برای درخواست‌های موازی) رفرش و تکرار می‌شود.
- خروج، توکن رفرش را باطل می‌کند؛ حتی اگر درخواست باطل‌سازی شکست بخورد، نشست محلی پاک می‌شود.
- نقش‌ها از `/api/auth/me` خوانده می‌شوند؛ گارد مسیر جایگزین مجوز API نیست.
- نقش‌های مجاز پنل: `Admin`، `BackOffice` و `Warehouse`.
- صفحات مدیریتی به نقش `Admin`/`BackOffice` و انبار به `Admin`/`BackOffice`/`Warehouse` محدود است.
- توکن، رمز یا هدر درخواست در لاگ یا خروجی HTML نوشته نمی‌شود.
- هیچ `dangerouslySetInnerHTML` در پروژه استفاده نمی‌شود.
- پیش‌نمایش Markdown با `react-markdown` و `rehype-sanitize` انجام می‌شود؛ HTML خام و
  لینک‌های `javascript:` رندر نمی‌شوند.
- نشانی‌های واردشده در ادمین (مقصد کمپین، لوگو، شبکه‌های اجتماعی) فقط `http`/`https`
  را می‌پذیرند.
- متن اسکریپت‌های تنظیمات سایت فقط به‌عنوان متن نمایش داده می‌شود و هرگز اجرا نمی‌شود.
- ذخیرهٔ تنظیمات سایت در UI برای نقش `Admin` فعال است و API هم با `AdminOnly` محافظت می‌شود.
- `npm audit --omit=dev` بدون آسیب‌پذیری است و باندل تولیدی source map ندارد.

## استقرار

این برنامه یک SPA استاتیک است. الگوی هدرهای امنیتی در `public/_headers` قرار دارد و در
بیلد به `dist/_headers` کپی می‌شود. پیش از استقرار، مقدار `connect-src` را با مبدأ واقعی
API (`VITE_API_BASE_URL`) جایگزین کنید.

بیلد تولیدی vendor را جدا می‌کند (`vendor-react`، `vendor-markdown`) تا کش مرورگر
بهتر کار کند.

### استقرار خودکار (GitHub Actions)

workflow **Deploy BackOffice** (`.github/workflows/deploy-backoffice.yml`) این پنل را روی
ریشهٔ سایت `admin.hobootein.ir` منتشر می‌کند:

1. `npm ci`، `npm run typecheck` و `npm run build` با `VITE_API_BASE_URL` از متغیر
   مخزن `API_BASE_URL`.
2. بررسی خروجی بیلد (`index.html`، `web.config`، `_headers`، حداقل یک باندل JS و نبود
   آدرس API لوکال در باندل).
3. تشخیص خودکار ریشهٔ سایت ادمین روی سرور (یا مقدار `FTP_DIR_BACKOFFICE` / ورودی
   `remote_dir`).
4. `mirror --delete` که فایل‌های باقی‌ماندهٔ پنل Blazor (`_framework/`، `_content/`،
   `appsettings.json`) را پاک می‌کند.
5. بررسی نهایی: وجود `index.html` و `assets/` و نبود `_framework`.

`public/web.config` قانون SPA fallback و هدرهای امنیتی IIS/Plesk را فراهم می‌کند؛ بدون آن
رفرش مسیرهایی مثل `/orders` به ۴۰۴ تبدیل می‌شود.

`connect-src` در CSP تولیدی باید مبدأ `VITE_API_BASE_URL` را شامل شود. فایل `.env.local`
هرگز نباید در مخزن ثبت شود.
