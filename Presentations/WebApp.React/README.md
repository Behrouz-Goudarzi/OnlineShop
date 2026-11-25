# فروشگاه React (WebApp.React)

نسخهٔ React + TypeScript فروشگاه آنلاین؛ همان API موجود `Presentations/Api` را مصرف می‌کند و همهٔ
قابلیت‌های فروشگاه Blazor (`Presentations/WebApp`) را پوشش می‌دهد.

## اجرا

```bash
cd Presentations/WebApp.React
npm install
cp .env.example .env.local   # در ویندوز: Copy-Item .env.example .env.local
npm run dev                  # http://localhost:5173
```

`VITE_API_BASE_URL` باید به API اشاره کند (پیش‌فرض توسعه: `https://localhost:7126`).
مبدأ توسعهٔ `http://localhost:5173` باید در `Cors:Origins` فایل
`Presentations/Api/appsettings.Development.json` حاضر باشد.

ساخت نسخهٔ تولید:

```bash
npm run build      # tsc --noEmit && vite build  →  dist/
npm run preview
```

## ساختار

```
src/
  api/
    client.ts              لایهٔ HTTP: هدرها، خطاها، رفرش یک‌باره روی 401
    config.ts              آدرس API و ریشهٔ اندپوینت‌ها
    types.ts               قراردادهای DTO
    cartId.ts              شناسهٔ پایدار سبد مهمان
    resources/<resource>/actions/<action>.ts
                           هر اکشن یک فایل: auth، catalog، cart، orders، shipping،
                           wishlist، comments، promotions، advertising، addresses،
                           content، site
  auth/                    AuthProvider، ذخیرهٔ توکن، مجوزها، گارد مسیر
  state/                   سبد خرید، علاقه‌مندی، مقایسه، تم
  components/              پوسته، هدر، فوتر، کارت محصول، اجزای UI
  pages/                   خانه، دسته‌ها، جست‌وجو، محصول، سبد، پرداخت، سفارش‌ها، …
  styles/                  توکن‌های طراحی، چیدمان، اجزا
```

هر قابلیت API در پوشهٔ ریسورس خودش و به‌صورت یک اکشن مستقل است؛ برای افزودن اندپوینت تازه فقط
یک فایل اکشن اضافه می‌شود و صفحه آن را import می‌کند.

## امنیت و احراز هویت

- توکن دسترسی فقط در حافظه نگه داشته می‌شود؛ توکن رفرش در `localStorage` ذخیره و در هر بار
  بارگذاری صفحه با `POST /api/auth/refresh` چرخانده می‌شود.
- درخواست‌های محافظت‌شده هدر `Authorization: Bearer` می‌گیرند؛ پاسخ 401 یک‌بار (و فقط یک‌بار
  هم‌زمان برای چند درخواست موازی) رفرش و سپس تکرار می‌شود.
- خروج، توکن رفرش را با `POST /api/auth/logout` باطل می‌کند.
- مسیرهای حساب، سفارش‌ها، سبد خرید نهایی و علاقه‌مندی با `RequireAuth` محافظت می‌شوند؛
  `RequireRole` برای مسیرهای نقش‌محور (مثل `BackOffice`) آماده است.
- ثبت سفارش با `Idempotency-Key` یکتا انجام می‌شود تا تلاش دوباره سفارش تکراری نسازد.

## SEO

هر صفحه با کامپوننت `Seo` عنوان، توضیح، Open Graph، `canonical` و `robots` را در `<head>`
می‌نویسد. صفحهٔ محصول JSON-LD از نوع `Product`/`Offer` تولید می‌کند و تصاویر با
`loading="lazy"` و `decoding="async"` بارگذاری می‌شوند.
