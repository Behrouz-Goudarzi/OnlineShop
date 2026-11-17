## ترتیب اجرای پیشنهادی

۱. تهیه نقشه مالکیت داده و مرز ماژول‌ها  
۲. توقف Migration خودکار در Startup  
۳. حذف `IUnitOfWork` و Context abstractionهای عمومی  
۴. انتقال `Identity` و `Catalog`  
۵. انتقال `Inventory`، `Content`، `Advertising` و `Engagement`  
۶. انتقال `Cart` و تثبیت Snapshot Contract  
۷. انتقال `Shipping`، `Payments` و `Accounting`  
۸. بازطراحی `Orders` و Orchestration بین‌ماژولی  
۹. بازسازی Composition Root و Connection String مشترک  
۱۰. انتقال کامل Endpointها به Feature Collocation  
۱۱. انتشار تدریجی با Feature Flag و Rollback بدون تغییر دیتابیس
