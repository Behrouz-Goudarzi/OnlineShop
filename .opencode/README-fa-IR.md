# تنظیمات AI این مخزن

تست‌شده روی OpenCode **v2.3.0** (`https://opencode.ai/config.json`؛ agentها با `debug agents` بررسی شدند).

## ساختار
| مسیر | نقش |
| --- | --- |
| `agents/architect.md`, `agents/reviewer.md` | تحلیل و بازبینی بدون ویرایش |
| `agents/pipeline.md` | ارکستراتور `/task`؛ بدون read/glob/grep/ویرایش/exec، فقط `.opencode/pipeline/models.md` را می‌خواند |
| `agents/pipeline-single.md` | حالت تک‌مدلی: همهٔ مرحله‌ها روی مدل همین نشست، بدون subagent، بدون تغییر مدل |
| `agents/prompt-engineer.md` | مترجم خط لوله: فقط مرحلهٔ ۱ (انگلیسی‌سازی) و مرحلهٔ ۷ (تحویل فارسی) |
| `agents/prompt-engineer-fallback.md` | مترجم پشتیبان مرحلهٔ ۱/۷ (`opencode/deepseek-v4.1-flash`)؛ fallback پیش‌تأییدشدهٔ جفت P1 |
| `pipeline/analyst-contract.md` | قرارداد تحلیل‌گر مرحلهٔ ۲/۳: دو گذر (کسب‌وکار، فنی)، هشت بخش، ترتیب خواندن دفتر اجرا |
| `pipeline/executor-contract.md` | قرارداد مشترک مجری‌ها: گزارش چهاربخشی، قاعدهٔ ویرایش `docs/` |
| `agents/analysts/free.md` | تحلیل‌گر T1 (`opencode/deepseek-v4.1-flash-free`)؛ محدود به سهمیهٔ رایگان |
| `agents/analysts/cheap.md` | تحلیل‌گر T3 (`opencode/deepseek-v4.1-flash`)؛ تحلیل‌گر پیش‌فرض Stage 1.5 |
| `agents/analysts/strong.md` | تحلیل‌گر T4 (`opencode/claude-sonnet-5-5`)؛ پرداختی، با همان گارد `ask` |
| `agents/analysts/gapgpt.md` | تحلیل‌گر P2، گزینهٔ پیشنهادی مرحلهٔ ۱.۵ (`gapgpt/deepseek-v4.1-flash`)؛ fallback آن `analysts/gapgpt-fallback` |
| `agents/analysts/gapgpt-fallback.md` | تحلیل‌گر پشتیبان P2 (`gapgpt/qwen3.8-flash`)؛ همان هشت بخش قرارداد |
| `agents/archivist.md` | ثبت‌کنندهٔ مرحلهٔ ۶.۵: یک entry و یک ردیف index؛ بدون ویرایش کد یا `docs/` |
| `agents/executors/*.md` | پنج سطح اجرا (T1..T5)؛ هر فایل یک مدل |
| `agents/executors/gapgpt.md` | مجری P3، گزینهٔ پیشنهادی مرحلهٔ ۴ (`gapgpt/deepseek-v4.1-flash`)؛ fallback آن `executors/gapgpt-fallback` |
| `agents/executors/gapgpt-fallback.md` | مجری پشتیبان P3 (`gapgpt/qwen3-coder`) |
| `commands/task.md` | نقطهٔ ورود `/task` |
| `commands/single-mode.md` | نقطهٔ ورود `/single-mode` برای حالت تک‌مدلی (همان agent) |
| `pipeline/models.md` | جدول سطح‌ها (اجرا و تحلیل)، سیاست انتخاب، قرارداد تأیید |
| `pipeline/ledger.md` | قرارداد دفتر اجرا: schema، سقف‌ها، شرط‌های نوشتن، append-only |
| `pipeline/prompt-template.md` | اسکلت پرامپت بهینه |
| `context/PROJECT.md` | تنها نقطهٔ ورود AI؛ جای `.ai/PROJECT_CONTEXT.md` |
| `context/LEDGER/index.md` | فهرست دفتر اجرا (جدیدترین اول، حداکثر ۶۰ خط) |
| `context/LEDGER/entries/` | یک فایل برای هر اجرا (حداکثر ۲۰ خط)؛ فقط `.gitkeep` در کپی تازه |
| `context/HISTORY.md` | آرشیو نشست‌ها (append-only) |
| `skills/dotnet-vertical-slice/` | router مهارت‌ها: انتخاب مهارت درست و قواعد مشترک؛ جزئیات طراحی در `references/` |
| `skills/module-structure-validation/` | گیت ساختار، visibility، Seedwork و Kernel؛ `PASS`/`BLOCKED` و توقف پیاده‌سازی |
| `skills/module-scaffold/` | ساخت ماژول/سرویس و اتصال endpointها به API میزبان به‌عنوان یک اسکوپ |
| `skills/feature-slice/` | یک command/query در ماژول؛ در صورت نیاز، فقط قرارداد provider |
| `skills/ef-dbcontext-configuration/` | DbContext، interface محلی و configuration هر aggregate در `Persistence` |
| `skills/ef-migration/` | ساخت migration بدون `database update` |
| `skills/external-provider-acl/` | پیاده‌سازی provider در `Infrastructures/ACLs`؛ قرارداد را می‌پرسد |
| `skills/exception-handling-pattern/` | بدون `try-catch` محلی؛ exception اختصاصی، پیام فارسی، کد خطا، `ThrowIf` |
| `skills/structured-logging/` | `ILogger` در اسکوپ مشخص، خروجی stdout، بدون secret |
| `skills/pipeline-conventions/` | قواعد عمومی خط لوله (مرحله‌ها، خواندن کران‌دار، دفتر اجرا) |

اسناد کسب‌وکار در `docs/` است و از راه زنجیرهٔ فهرست خوانده می‌شود: `docs/README.md` → `docs/business/README.md` یا `docs/tech/README.md` → فهرست ماژول → فهرست ویژگی → فقط اسناد همان فهرست. هیچ دادهٔ کسب‌وکاری در `.opencode/` نیست.

## استفاده
`/task <درخواست>` — یا agent را روی `pipeline` بگذارید.

اجرای غیرتعاملی:
```sh
opencode-cli.exe run --agent pipeline "<درخواست>"
```

### اجرای دستی با GapCode (Stage 5)

اگر در Stage 4 گزینهٔ «GapCode manual» را انتخاب کنید، pipeline به‌جای اجراکنندهٔ OpenCode منتظر
اجرای دستی می‌ماند:

1. پرامپت تأییدشده را در `%TEMP%\task-prompt.md` (UTF-8) ذخیره کنید؛ دو خط «`AGENTS.md` و
   `.opencode/pipeline/executor-contract.md` را اول بخوان و اجرا کن؛ `.opencode/context/` را ویرایش نکن»
   را به ابتدای آن و بلوک گزارش چهاربخشی (WHAT_CHANGED، VERIFICATION، RISKS، SUMMARY) را به انتهای آن
   اضافه کنید.
2. از ریشهٔ مخزن در cmd اجرا کنید:
   `gapcode exec -m deepseek-v4.1-flash -s workspace-write - < "%TEMP%\task-prompt.md"`
3. گزارش نهایی GapCode را در چت برگردانید.

`gapcode` یک runtime جداگانه است، نه مدل OpenCode؛ کیف پول GapCode از کیف پول API جداست و شارژ یکی
موجودی دیگری را تغییر نمی‌دهد. اگر `gapcode` روی PATH نیست، از `%USERPROFILE%\.gapcode\bin\gapcode.cmd`
استفاده کنید. `-s danger-full-access` فقط پس از پذیرش ریسک و وقتی sandbox مانع restore/build شود.

## کپی به مخزن دیگر
1. `.opencode/` را کپی کنید — اما محتوای `.opencode/context/LEDGER/entries/` و فایل
   `.opencode/context/HISTORY.md` را کپی **نکنید**؛ فقط `.gitkeep` و ساختار پوشه‌ها بماند. همین
   `.opencode/` بدون هیچ entry هم کامل کار می‌کند (وضعیت خالی در `context/LEDGER/index.md` تعریف شده).
   از `docs/` تنها `docs/README.md` را ببرید (بقیهٔ `docs/` مختص این محصول است).
2. مقادیر ماشین را به‌روز کنید: `model:` در `agents/prompt-engineer.md`،
   `agents/prompt-engineer-fallback.md`، `agents/analysts/*.md` (شامل `gapgpt.md` و
   `gapgpt-fallback.md`) و `agents/executors/*.md` (شامل `gapgpt.md` و `gapgpt-fallback.md`)، و
   ردیف‌های `pipeline/models.md`. هر `model:` باید دقیقاً با ردیفی از `models.md` که همان agent ID را
   نام می‌برد برابر باشد؛ فایل‌های جدید هم مثل بقیه به همین هم‌گام‌سازی نیاز دارند.
3. اگر executor یا analyst اضافه/حذف کردید، خط `subagent` متناظر را در `agents/pipeline.md` هم به‌روز کنید.
4. `opencode.jsonc` دست نخورده می‌ماند؛ نیازی به تغییر `default_agent` نیست. تغییر agent/مهارت با
   ذخیرهٔ فایل اعمال می‌شود؛ restart لازم نیست.

## غیرفعال/حذف
- موقت: از `/task` استفاده نکنید.
- دائمی: `agents/pipeline.md`، `agents/prompt-engineer.md`، `agents/prompt-engineer-fallback.md`،
  `pipeline/analyst-contract.md`، `agents/analysts/` (شامل `gapgpt.md` و `gapgpt-fallback.md`)،
  `agents/archivist.md`، `agents/executors/` (شامل `gapgpt.md` و `gapgpt-fallback.md`)،
  `commands/task.md`، `pipeline/`، `context/LEDGER/`، `skills/pipeline-conventions/`،
  `agents/pipeline-single.md`، `commands/single-mode.md`، `README-fa-IR.md`
  را حذف کنید. هیچ چیز بیرون `.opencode/` تغییر نکرده است.

## محدودیت‌ها
- اجرای خودکار «هر پیام» وجود ندارد؛ `/task` یا agent صریح لازم است.
- ترتیب مراحل با پرامپت تضمین می‌شود؛ تنها گاردهای سخت: نبود ویرایش/exec در ارکستراتور
  و `ask` برای T4/T5.
- subagent در پس‌زمینه اجرا می‌شود؛ پاسخ ممکن است در دو نوبت برسد. فقط ثبت اجرا (۶.۵) و تحویل فارسی (۷)
  هم‌زمان اجرا می‌شوند، چون هر دو فقط از گزارش اجرا می‌خوانند. سایر مراحل به پاسخ مرحلهٔ قبل وابسته‌اند و
  در هر نوبت بیش از یک نویسنده وجود ندارد. دستورهای تأیید که خروجی build، دیتابیس یا پورت مشترک دارند
  هم‌زمان اجرا نمی‌شوند؛ خواندن‌های مستقل را می‌توان دسته‌ای اجرا کرد.
- وضعیت مدل‌ها در ۲۰۲۶-۱۱-۱۴: T1 (`opencode/deepseek-v4.1-flash-free`) محدود به سهمیهٔ رایگان است و
  T2 (`opencode/gpt-6-luna`) با `Upstream response was not valid JSON` شکست می‌خورد؛ پیش‌فرض T3
  (`opencode/deepseek-v4.1-flash`، ۰.۳/۱.۲) است. تحلیل‌گر پیش‌فرض `analysts/cheap` و مجری پیش‌فرض
  `executors/deepseek` است. جفت‌های GapGpt (P2/P3) در `pipeline/models.md` غیرفعال‌اند و فقط از راه
  tier-up یا درخواست صریح کاربر پیشنهاد می‌شوند. مترجم پشتیبان `prompt-engineer-fallback` روی
  `opencode/deepseek-v4.1-flash` است؛ هر جابه‌جایی به fallback به کاربر گفته و در دفتر اجرا ثبت می‌شود.
- GapCode (نسخهٔ 0.164.3) یک runtime جداگانه با کیف پول جدا از API است؛ در Stage 4 می‌توان
  «GapCode manual» را انتخاب کرد. فقط `deepseek-v4.1-flash` پیشنهاد می‌شود و قیمت per-token آن در
  کاتالوگ GapCode منتشر نشده است.
- برای بازگشت به مدل رایگان، فقط در صورت وجود سهمیه، خط `model:` را در
  `agents/prompt-engineer.md`، `agents/analysts/cheap.md`،
  `agents/pipeline.md` و `agents/executors/free-deepseek.md` به
  `opencode/deepseek-v4.1-flash-free` برگردانید.
- مدل محلی/آفلاین عمداً حذف شده است؛ مدل ۹B محلی کل بودجهٔ خروجی را صرف reasoning می‌کرد و متن خالی برمی‌گرداند.
- اجرای `question` در `run` غیرتعاملی پشتیبانی نمی‌شود؛ خط لوله در Stage 1.5 (انتخاب تحلیل‌گر) یا
  Stage 4 با پیام `APPROVAL_REQUIRED` متوقف می‌شود و بدون تأیید نه تحلیل می‌کند نه اجرا. برای مسیر کامل
  از TUI/دسکتاپ استفاده کنید.
- دفتر اجرا فقط شاهد اجراهای گذشته است، نه قاعده؛ entry قدیمی‌تر از فایل‌هایش پیش از استناد دوباره
  بررسی می‌شود و اصلاح همیشه entry جدید است، نه بازنویسی.
- `~/.config/opencode/service.json` رمز متنی دارد؛ آن پوشه را با مخزن کپی نکنید.
