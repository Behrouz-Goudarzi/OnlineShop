# TASK-SEC-001 — محدودسازی bootstrap هویت در Production

## پیام کاربر

TASK-SEC-001 — حذف ساخت حساب privileged با credential ثابت

هدف: جلوگیری از ایجاد حساب Admin/BackOffice با credential ثابت هنگام اجرای Production. انتظار کاربر این است که startup معمول Production حساب نمونه نسازد، مسیر ایجاد نخستین حساب مشخص و امن باشد و شکست عملیات role/user بی‌صدا نادیده گرفته نشود.

## پاسخ و تغییرات

اجرای `IdentitySeeder` در `Presentations/Api/Program.cs` فقط به محیط Development محدود شد؛ بنابراین startup معمول Production دیگر حساب‌های نمونهٔ Identity را ایجاد نمی‌کند. برای bootstrap تولید باید از مسیر عملیاتی کنترل‌شدهٔ ایجاد کاربر privileged استفاده شود، نه startup عمومی.

در `Services/Identity/Identity/IdentitySeeder.cs` شکست ساخت role و شکست افزودن role به user اکنون با `InvalidOperationException` متوقف‌کنندهٔ bootstrap اعلام می‌شود. مقدار credential در این گزارش ثبت یا بازگو نشده است.
