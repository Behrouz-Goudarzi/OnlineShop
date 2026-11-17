## فصل ۵: نقش‌ها و بازیگران

| نقش | توضیح | مجوز/Policy | وضعیت |
|---|---|---|---|
| مشتری (Customer) | ثبت‌نام، ورود، جستجو، سبد، سفارش، نظر، علاقه‌مندی | `Customer` (Authenticated) | Implemented |
| فروشنده/عملیاتی (BackOffice) | مدیریت کالا، سفارش، انبار، حسابداری، تبلیغات، محتوا، تنظیمات | `BackOffice` (Admin/BackOffice) | Implemented |
| مدیر سیستم (Admin) | مدیریت کاربرها، نقش‌ها، تنظیمات حساس | `AdminOnly` | Implemented |
| کارکنان انبار | ثبت رسید، اصلاح موجودی، شمارهрование انبار | `BackOffice` (پیشنهادی) | Proposed |
| کاربران مالی | ثبت سند، تراز آزمایشی، حساب | `BackOffice` (پیشنهادی) | Proposed |
| تأمین‌کننده | ثبت فاکتور خرید، درخواست پرداخت | ندارد | Missing |
| مشتری مهمان (Guest) | جستجو، سبد، سفارش بدون ثبت‌نام | Anonymous / Optional | Implemented (CustomerId nullable) |
| سرویس پرداخت External | Callback درگاه، استعلام وضعیت | ندارد | Missing |
| شرکت حمل‌ونقل | مرسوله، رهگیری، تحویل | ندارد | Missing |
| SMS Provider | ارسال OTP و اعلان | ندارد | Missing |

**نقش‌های تأییدنشده (Proposed)**: کارکنان انبار، کاربران مالی،つニア магазин (POS operator).

---

---
