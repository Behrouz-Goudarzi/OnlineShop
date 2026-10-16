# الزام ورود میزبان‌ها و خطای API

## کاربر
در `Presentations/BackOffice/BackOffice.csproj` و `Presentations/WebApp/WebApp.csproj` الزام ورود، لینک‌ها و مکانیزم‌های ورود تعبیه شود و خطای دریافت اطلاعات API در هر دو پروژه بررسی شود.

## دستیار
هر دو Router با `AuthSession` محافظت شدند: تمام routeهای BackOffice بدون ورود به صفحه Login می‌روند و routeهای حساب، سفارش، checkout و wishlist در WebApp نیازمند ورود هستند. لینک حساب/ورود به هدر WebApp و خروج به هدر BackOffice اضافه شد. مسیر login BackOffice role-specific شد و Bearer handler آن استفاده می‌شود. API Catalog با curl بررسی و پاسخ 200 معتبر دریافت شد؛ مشکل دریافت سفارش‌ها ناشی از نیاز جدید endpoint به احراز هویت بود و با gate ورود UI کنترل شد. build هر دو میزبان بدون خطا و هشدار انجام شد (BackOffice در مسیر خروجی موقت به‌دلیل قفل DLL توسط Visual Studio).
