# Catalog, content, shipping and engagement — challenge scenarios

## Normal flow

- **Catalog**: admin creates a product, adds images and a category, sets price and stock, publishes it. The storefront lists it, and the product page renders structured data.
- **Content**: admin writes a page or story, previews it, publishes it. The storefront reads it by slug.
- **Shipping**: admin defines zones, methods and delivery slots. The storefront quotes the fee and offers only the slots with capacity.
- **Engagement**: a customer writes a review; it stays hidden until moderated. Contact messages land in the admin inbox.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Publish a product with no image or no category | Broken storefront card | Publish requires at least one image and a category | `422` `catalog.publish_incomplete` | «برای انتشار، تصویر و دسته‌بندی لازم است.» | Stays `Draft` | `T-CAT-001` | Open |
| Two admins edit the same product | Lost update | Rowversion + `If-Match` (D-14) | `409` `product.concurrency_conflict` | «این کالا توسط کاربر دیگری تغییر کرد؛ صفحه را تازه کنید.» | Client reloads | `T-CAT-002` | Open |
| Archive a product that is in someone's cart | Cart references a dead product | Archive is allowed, but the cart revalidates and drops the line | `200` + `cart.product_unavailable` | «این کالا از فروش خارج شد و از سبد حذف شد.» | Cart line removed | `T-CAT-003` | Open |
| Upload an image with a wrong type or oversized file | Stored junk | Type, size and magic bytes checked | `415` `upload.type_not_allowed` | «فقط تصویر JPG/PNG/WebP تا ۵ مگابایت.» | Discarded | `T-CAT-004` | Covered (`ImageUploadPolicyTests`) |
| Duplicate category slug | Ambiguous URLs | Slug is unique per parent | `409` `catalog.slug_conflict` | «این نامک قبلاً استفاده شده است.» | None | `T-CAT-005` | Open |
| Story with no media | Empty viewer | A slide requires an image or a clip | `400` | «هر اسلاید باید تصویر یا ویدئو داشته باشد.» | None | `T-CAT-006` | Covered (`StoriesPanel.test.tsx`) |
| Publish a page with a slug that already exists | Two pages at one URL | Slug is unique | `409` `content.slug_conflict` | «این نامک قبلاً استفاده شده است.» | None | `T-CNT-001` | Open |
| Content page requested by an old slug | 404 on a shared link | Slug history answers with a 301 | `301` | — | Redirect | `T-CNT-002` | Open |
| Contact message spam | Inbox flood | Rate limit per IP plus a honeypot field | `429` | «تعداد پیام‌ها زیاد است.» | None | `T-CNT-003` | Open |
| Review with profanity or a link | Abusive content published | Reviews are hidden until moderated; links stripped | `201` (pending) | «نظر شما پس از بررسی منتشر می‌شود.» | Stays hidden | `T-CNT-004` | Partial (moderation exists) |
| Zone without any method | Unshippable zone | A zone must have at least one active method before it is offered | `422` `shipping.zone_incomplete` | «برای این منطقه روش ارسال تعریف نشده است.» | Zone hidden at checkout | `T-SHP-001` | Open |
| Delivery slot capacity reached | Overbooking | Conditional capacity decrement at order creation | `409` `shipping.slot_full` | «این بازهٔ تحویل پر شد.» | Slot list refreshed | `T-SHP-002` | Covered (`ParallelSlotCapacityTests.A_delivery_slot_is_never_overbooked`) |
| Slot end before start | Invalid window | `DeliverySlot` requires end > start | `400` | «پایان بازه باید بعد از شروع باشد.» | None | `T-SHP-003` | Covered (`SlotsPanel.test.tsx`) |
| Shipping fee when subtotal crosses free-shipping threshold | Wrong fee | `ShippingMethod.CalculateFee` returns zero above the threshold | `200` | — | None | `T-SHP-004` | Covered (`ShippingDomainTests`) |
| Zone-method mismatch | Method offered outside its zone | Only methods linked to the zone are returned | `200` | — | None | `T-SHP-005` | Partial (matrix exists) |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Published products | count where status = Published | catalog (`/catalog`) |
| Products without an image | count of published products with zero images | catalog (`screen: —`) |
| Moderation backlog | comments in `Pending` | engagement (`/engagement`) |
| Shipping cost per order | shipping revenue ÷ paid orders | reports (`screen: —`) |
| Slot utilisation | booked ÷ capacity per slot | shipping (`screen: —`) |
