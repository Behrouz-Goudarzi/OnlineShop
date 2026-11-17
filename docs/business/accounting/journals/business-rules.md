## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-ACC-001 | حسابداری | هر سطر سند باید یا Debit داشته باشد یا Credit، نه هر دو و نه هیچ‌کدام. | `JournalEntry.AddLine` | Implemented |
| BR-ACC-002 | حسابداری | در زمان Post، مجموع Debit باید برابر مجموع Credit باشد. | `JournalEntry.Post` | Implemented |
| BR-ACC-003 | حسابداری | سند Post شده قابل تغییر نیست. | `JournalEntry.AddLine` | Implemented |
