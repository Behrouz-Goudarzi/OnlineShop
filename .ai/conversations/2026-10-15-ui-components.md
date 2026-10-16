# UI components — 2026-10-15

## User

Alert
App Bar
Avatar
Badge
Breadcrumbs
Breakpoint Provider
Button
Button FAB
Button FAB Menu
Button Group
Icon Button
Toggle Icon Button
Card
Carousel
Bar Chart
Donut Chart
Heat Map Chart
Line Chart
Pie Chart
Radar Chart
Rose Chart
Sankey Chart
Scatter Plot Chart
Stacked Bar Chart
Time Series Chart
Universal Chart
Chip Set
Chips
Collapse
Container
Data Grid
Dialog
Divider
Drawer
Drop Zone
Element
Exit Prompt
Expansion Panels
Focus Trap
Autocomplete
Check Box
Field
File Upload
Form
Numeric Field
Radio
Select
Slider
Switch
Text Field
Toggle Group
Grid
Hidden
Highlighter
Hotkey
Icons
Image
Link
List
Menu
Message Box
Nav Menu
Overlay
Pagination
Paper
Color Picker
Date Picker
Date Range Picker
Time Picker
Popover
Progress
Rating
Scroll To Top
Simple Table
Skeleton
Snackbar
Spacer
Split Panel
Stack
Stepper
Swipe Area
Table
Tabs
Timeline
Tool Bar
Tooltip
Tree View
Typography
کامپوننت های ریز تر رو هم ایجاد کن برای فریم ورک با شرایط قبلی حالت سلکت رو هم نداشته باشند منظور بردر نداشته باشند و موشن ها آهسته تر قابل دیدن و حس کردن باشه

## Assistant

کامپوننت‌های ریزتر را به کتابخانه اضافه می‌کنم و ظاهرشان را با همان گلس غالب و تم روشن/تاریک هماهنگ می‌کنم. خطوط دور کامپوننت‌ها را حذف می‌کنم و حرکت‌ها را آرام‌تر می‌کنم؛ نشانگر فوکوس کیبورد را برای دسترسی‌پذیری نگه می‌دارم.

## Assistant

ساختار کامپوننت‌های عمومی را از اجزای مخصوص فروشگاه جدا کردم. ورودی‌ها، دکمه‌ها و اجزای پایه در حال اضافه شدن‌اند؛ جدول‌ها، نمودارها و پنجره‌ها هم API قابل استفاده و رفتار مستقل خواهند داشت، همراه با صفحهٔ نمونه برای بررسی آن‌ها.

## Assistant

کامپوننت‌های جدول و نمودار هم اضافه شدند: جدول جست‌وجو، مرتب‌سازی و صفحه‌بندی دارد و نمودارها با SVG رندر می‌شوند. اکنون استایل مشترک بدون بردر، حرکت‌های آرام‌تر و صفحهٔ نمایش کامپوننت‌ها را تکمیل می‌کنم و بعد بیلد و آزمون‌های مرتبط را اجرا می‌کنم.

## Assistant

بیلد WebApp با کامپوننت‌های جدید بدون خطا و هشدار انجام شد. صفحهٔ نمونه در مسیر `/components` آماده است؛ آزمون‌های رفتار فرم، جدول و نمودارها را اضافه می‌کنم و اتصال پیش‌نمایش مرورگر را هم برای بررسی ظاهر امتحان می‌کنم.

## Assistant

آزمون‌ها تا اینجا موفق‌اند: ۴۳ آزمون .NET و ۱۹ آزمون JavaScript، شامل فرم، جدول، نمودارها و رفتار فوکوس و میانبرها. اتصال Chrome برقرار نشد، بنابراین بررسی بصری مرورگر هنوز انجام نشده؛ راهنمای مصرف و ثبت نتیجهٔ کار را تکمیل می‌کنم.

## Assistant

هر ۸۸ مورد فهرست شما پوشش داده شد؛ با دو جزء پایه، کتابخانه اکنون ۹۰ کامپوننت دارد. بیلد نهایی Release بدون خطا و هشدار موفق بود و مجموع ۶۳ آزمون هم پاس شد. نمونه‌های قابل تعامل در `/components` و راهنمای API در کتابخانه قرار دارند.

## Changes and validation

- New namespace `OnlineShop.Storefront.Components.UI`: 62 Razor components and 28 concrete C# component classes. All 88 requested public component names were checked against the source inventory; no names missing. Extra components are the shared Chart engine and individual ExpansionPanel.
- General UI is independent from backend configuration/state registration. Grocery localization injection moved from root imports to relevant store folders. The root imports still provide shared namespace declarations.
- Added typed two-way bindings, EditContext/DataAnnotations form integration, client-side searchable/sortable/paged grid, navigation/selection/disclosure controls, native modal dialogs and focus return, browser utilities with disposal, and 12 SVG chart variants including DAG Sankey.
- New final CSS layer `ui.css`: borderless light/dark glass, softened neumorphic depth, selected tint/depth, preserved keyboard focus, 620–850ms motion, reduced-motion handling, RTL/responsive controls.
- Added interactive Persian RTL gallery `Shared/Storefront/Pages/ComponentsGallery.razor` at `/components` and `Shared/Storefront/UI-COMPONENTS.md` with inventory, usage, APIs and limitations.
- Validation: `dotnet build Presentations/WebApp/WebApp.csproj -c Release --nologo` passed, zero warnings/errors. `dotnet test Tests/Storefront.Tests/Storefront.Tests.csproj -c Release --nologo`: 44 passed. Node tests for UI/theme/service worker: 19 passed. Gallery rendered in HtmlRenderer.
- Chrome runtime discovery succeeded, but session connection failed because Chrome was not connected; no real browser visual/device verification is claimed.
- Repository-wide diff whitespace check found an existing unrelated trailing blank line in `Presentations/Api/Program.cs`; left unchanged. Narrow relevant diff check passed.
- Scope limits are documented: grid is client-side, charts have SVG/native-title interaction and data tables rather than advanced zoom/pan/editing; pickers use native Gregorian browser controls; autocomplete uses datalist; file controls select files and do not upload automatically.
- No branch, commit, remote operation, backend behavior change, or unrelated change cleanup.

## Assistant final

۹۰ کامپوننت اضافه شد؛ تمام موارد فهرست شما پوشش داده شدند.

- گلس غالب، تم روشن/تاریک و بدون بردر
- حرکت‌های آرام‌تر با زمان ۶۲۰ تا ۸۵۰ میلی‌ثانیه
- صفحهٔ نمونه: `/components`
- راهنمای استفاده: `Shared/Storefront/UI-COMPONENTS.md`

بیلد Release و ۶۳ آزمون موفق بودند. بررسی بصری Chrome به‌دلیل برقرارنشدن اتصال انجام نشد.
