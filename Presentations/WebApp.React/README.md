# فروشگاه React (WebApp.React)

نسخهٔ React + TypeScript فروشگاه آنلاین؛ همان API موجود `Presentations/Api` را مصرف می‌کند.
این پروژه تنها فروشگاه مشتری است و پروژهٔ Blazor `Presentations/WebApp` حذف شده است.

## اجرا

```bash
cd Presentations/WebApp.React
npm install
cp .env.example .env.local   # در ویندوز: Copy-Item .env.example .env.local
npm run dev                  # http://localhost:5173
```

`VITE_API_BASE_URL` باید به API اشاره کند (پیش‌فرض توسعه: `https://localhost:7126`) و
`VITE_SITE_URL` مبدأ عمومی فروشگاه است که در canonical، Open Graph و sitemap استفاده می‌شود.
مبدأ توسعهٔ `http://localhost:5173` باید در `Cors:Origins` فایل
`Presentations/Api/appsettings.Development.json` حاضر باشد.

ساخت نسخهٔ تولید:

```bash
npm run build      # tsc --noEmit && vite build && prerender  →  dist/
npm run preview
```

`npm run prerender` روی `dist` موجود می‌نویسد؛ اگر داستانی از ورودی حذف شود، ممکن است HTML قبلی آن
روی دیسک بماند، حتی وقتی manifest و sitemap به‌روزند و verifier موفق است. برای تهیهٔ خروجی Storefront،
workflow انتشار از `npm run build` استفاده می‌کند؛ prerender مستقل جایگزین آن نیست.

`npm run build` بعد از ساخت باندل، اسکریپت `scripts/prerender.mjs` را اجرا می‌کند. به‌صورت پیش‌فرض
این مرحله آفلاین است و فقط مسیرهای ثابت را می‌سازد؛ برای prerender کاتالوگ واقعی، فقط در build
انتشار `PRERENDER_CATALOG=true` را صریح تنظیم کنید. این مجوز build با `VITE_API_BASE_URL` که
آدرس API زمان اجرای فروشگاه را تعیین می‌کند مستقل است. workflow انتشار علاوه بر آن verifier را
با `PRERENDER_REQUIRE_CATALOG=true` اجرا می‌کند تا خروجی fallback برای انتشار پذیرفته نشود.
در این حالت، مسیرهای جزئیات داستان (`/stories/<slug>`) در sitemap باید دقیقاً با
`public-routes.json.storyPaths` همان ساخت برابر باشند؛ مسیر کم یا اضافه خطاست. باقی‌ماندن HTML
قدیمی در `dist` به‌تنهایی خطا نیست و URL آن را وارد sitemap نمی‌کند.

در حالت انتشار، اسکریپت برای هر محصول،
دسته و استوری یک `index.html` واقعی با عنوان، توضیح، canonical و JSON-LD می‌سازد و
`dist/sitemap.xml` و `dist/robots.txt` را از همان کاتالوگ می‌نویسد. اگر API در زمان build در دسترس
نباشد، build انتشار شکست می‌خورد تا خروجی مسیرهای ثابت به‌جای کاتالوگ واقعی منتشر نشود.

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

## SEO، GEO، AEO، AIO و SXO

- **SEO:** هر صفحه با `components/ui/Seo.tsx` عنوان، توضیح، canonical، robots، Open Graph،
  Twitter Card و `hreflang` را می‌نویسد؛ `scripts/prerender.mjs` همین اطلاعات را در HTML
  از پیش ساخته‌شدهٔ هر مسیر هم قرار می‌دهد تا خزنده‌های بدون جاوااسکریپت هم آن را ببینند.
  `sitemap.xml`، `robots.txt` و مسیرهای خصوصی `noindex` مدیریت می‌شوند.
- **GEO/AEO:** داده ساختاریافتهٔ `Organization`، `WebSite` + `SearchAction`، `Product` + `Offer`،
  `BreadcrumbList`، `FAQPage`، `CollectionPage`، `ItemList`، `Article` و `Recipe` (برای استوری‌ها)
  فقط از داده‌های واقعی ساخته می‌شود. هر صفحهٔ محصول و استوری یک بلوک «پاسخ کوتاه» و
  پرسش‌های رایج قابل مشاهده دارد که همان متن JSON-LD است.
- **AIO:** `public/llms.txt` خلاصهٔ قابل خواندن برای موتورهای پاسخ است و ربات‌های
  `GPTBot`/`OAI-SearchBot`/`PerplexityBot` در `robots.txt` مجاز شده‌اند.
- **SXO:** جست‌وجوی زندهٔ هدر با پیشنهاد محصول و دسته، تاریخچهٔ جست‌وجو، ناوبری با کلید،
  breadcrumb، فیلتر و صفحه‌بندی، و حالت‌های خالی/خطا.

## PWA

- `public/manifest.webmanifest` با آیکون‌های ۱۹۲/۵۱۲ و maskable، میان‌برهای جست‌وجو/سبد/پیشنهادها.
- `public/sw.js`: پیش‌کش پوستهٔ برنامه، صفحهٔ آفلاین (`public/offline.html`)، استراتژی
  network-first برای ناوبری، stale-while-revalidate برای دارایی‌ها و کش کوتاه فقط برای
  دادهٔ عمومی کاتالوگ. درخواست‌های سبد/سفارش/احراز هویت هرگز کش نمی‌شوند.
- `components/pwa/` نصب برنامه و اعلان نسخهٔ تازه را نشان می‌دهد؛ سرویس‌ورکر فقط در build
  تولیدی ثبت می‌شود.

آیکون‌ها با `npm run icons` بازتولید می‌شوند (`scripts/make-icons.mjs`، بدون وابستگی خارجی).

## Deterministic prerender fixture

`npm test` runs the deterministic prerender check after the storefront and prerender test suites. The
fixture uses a local loopback-only API with fixed product, category, and story responses; it never
contacts the configured API or a database. Both runs use an isolated copy of `scripts/prerender.mjs`
and a fixed HTML shell. Generated files are stored under
`scripts/.prerender-fixture-output/dist/run-1` and `run-2`; that directory is ignored by Git and can
be regenerated by the fixture command.

```bash
npm run prerender:fixture-test -- --run=1
npm run prerender:fixture-test -- --run=2
npm run test:prerender:deterministic
```

After the two individual runs, compare them with `diff -r` from the fixture output directory:

```bash
cd scripts/.prerender-fixture-output
diff -r dist/run-1 dist/run-2
```

The deterministic command creates both runs and checks that the relative file lists and every file's
bytes match. It recreates only run directories inside its marked, ignored fixture-output folder.
