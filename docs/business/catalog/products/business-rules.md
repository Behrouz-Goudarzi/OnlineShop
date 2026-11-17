## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-CAT-001 | قیمت‌گذاری | قیمت برای فروش وزنی (Gram) به صورت PricePerGram ذخیره می‌شود (PricePerKilogram / 1000). | `QuantityPricingPolicy.ByWeight` | Implemented |
| BR-CAT-002 | قیمت‌گذاری | minimumOrderQuantity و orderIncrement باید > ۰ باشند. | `QuantityPricingPolicy` ctor | Implemented |
| BR-CAT-003 | تخفیف | درصد تخفیف باید ۰-۱۰۰ باشد. | `QuantityDiscountTier` ctor | Implemented |
| BR-CAT-004 | تخفیف | اگر政ـدینه non-stackable فعال باشد، فقط همان اعمال می‌شود. | `Product.CalculatePrice` | Implemented |
| BR-CAT-005 | محصول |bundle باید حداقل یک BundleItem داشته باشد. | `Product.Create` / ctor | Implemented |
| BR-CAT-006 | محصول | تگ حداکثر ۲۰ تعداد و طول ۲-۶۴ کاراکتر. | `Product.AddTag` / `ProductTag.Create` | Implemented |
| BR-CAT-007 | محصول | محصولات مرتبط حداکثر ۲۴ و不能 self-related. | `Product.AddRelatedProduct` | Implemented |
| BR-CAT-008 | وضعیت | Archived قابل Edit نیست؛ Archived قابل Publish نیست. | `Product.EnsureEditable`, `Product.Publish` | Implemented |
