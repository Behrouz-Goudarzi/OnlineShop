# Auth client registration

## User

پس از ورود، درخواست `/api/auth/me` با 401 برمی‌گردد و BackOffice به‌دلیل ثبت نبودن `BackOffice.Data.AuthApiClient` در DI در حالت loading می‌ماند.

## Assistant

`AuthApiClient` در DI میزبان BackOffice ثبت شد. همچنین `AuthApiClient` مشترک Storefront به `BearerTokenHandler` متصل شد تا درخواست‌های احراز هویت‌شدهٔ پروفایل bearer token داشته باشند.
