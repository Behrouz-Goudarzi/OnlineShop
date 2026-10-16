# WebApp cart conflict and startup

## User

افزودن محصول پس از یک بار موفقیت با 409 مواجه می‌شود، حساب 401 می‌دهد و WebApp دیر بالا می‌آید.

## Assistant

بارگذاری اولیهٔ wishlist از `StorefrontShell` حذف شد چون endpoint واقعی wishlist هنوز وجود ندارد و همین startup را معطل می‌کرد. `CartStateService` نیز پس از 409، cart سرور را refresh و mutation را یک‌بار retry می‌کند. Build WebApp موفق بود.
