// skill: markdown-editor + static-pages
// A drafting surface for storefront copy. The draft lives in this browser until it is
// published through the back office, so nothing here can overwrite live content by accident.
import { useEffect, useMemo, useState } from 'react';
import { StaticPage } from '../components/content/StaticPage';
import { Button } from '../components/ui/Button';
import { FloatingField } from '../components/ui/FloatingField';
import { MarkdownEditor } from '../components/ui/MarkdownEditor';
import { Seo } from '../components/ui/Seo';
import { useToast } from '../components/ui/ToastProvider';

const STORAGE_KEY = 'onlineshop.editor.draft';

const starter = `## چرا این متن؟

این صفحه برای نوشتن و بازبینی متن‌های فروشگاه است. متن را اینجا بنویسید، پیش‌نمایش را ببینید و وقتی آماده بود در پنل مدیریت منتشر کنید.

## نکته‌های نگارش

- هر بخش را با یک سرتیتر روشن شروع کنید.
- از ادعای عددی و آمار بدون منبع پرهیز کنید.
- جمله‌ها را کوتاه نگه دارید تا در موبایل راحت خوانده شوند.

## انتشار

متن نهایی از طریق پنل مدیریت در بخش محتوا منتشر می‌شود.`;

interface Draft {
  title: string;
  markdown: string;
}

function readDraft(): Draft {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return { title: 'پیش‌نویس صفحه', markdown: starter };
    const parsed = JSON.parse(raw) as Partial<Draft>;
    return {
      title: typeof parsed.title === 'string' ? parsed.title : 'پیش‌نویس صفحه',
      markdown: typeof parsed.markdown === 'string' ? parsed.markdown : starter
    };
  } catch {
    return { title: 'پیش‌نویس صفحه', markdown: starter };
  }
}

export function ContentEditorPage() {
  const toast = useToast();
  const [draft, setDraft] = useState<Draft>(readDraft);
  const [saved, setSaved] = useState(true);
  const [mode, setMode] = useState<'write' | 'read'>('write');

  useEffect(() => {
    if (saved) return;
    function warn(event: BeforeUnloadEvent) {
      event.preventDefault();
      event.returnValue = '';
    }
    window.addEventListener('beforeunload', warn);
    return () => window.removeEventListener('beforeunload', warn);
  }, [saved]);

  const words = useMemo(() => draft.markdown.trim().split(/\s+/).filter(Boolean).length, [draft.markdown]);

  function update(next: Partial<Draft>) {
    setDraft((current) => ({ ...current, ...next }));
    setSaved(false);
  }

  function save() {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(draft));
      setSaved(true);
      toast.push('success', 'پیش‌نویس در همین مرورگر ذخیره شد.');
    } catch {
      toast.push('error', 'ذخیره‌سازی مرورگر در دسترس نیست. متن را کپی کنید تا از دست نرود.');
    }
  }

  return (
    <>
      <Seo title="ویرایش متن صفحه" description="پیش‌نویس متن صفحه‌های فروشگاه." canonicalPath="/editor" noIndex />
      <header className="page-heading">
        <p className="eyebrow">محتوا</p>
        <h1>ویرایش متن صفحه</h1>
        <p className="muted">
          {words} واژه · {saved ? 'همه‌چیز ذخیره شده است' : 'تغییرات ذخیره نشده'}
        </p>
      </header>

      <div className="flex flex-wrap items-center justify-between gap-2">
        <div role="tablist" aria-label="حالت صفحه" className="neu-raised flex rounded-control bg-surface p-1">
          {(['write', 'read'] as const).map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={mode === item}
              onClick={() => setMode(item)}
              className={
                mode === item
                  ? 'min-h-10 rounded-control bg-primary px-4 text-sm text-on-primary'
                  : 'min-h-10 rounded-control px-4 text-sm text-ink hover:text-primary'
              }
            >
              {item === 'write' ? 'نوشتن' : 'خواندن'}
            </button>
          ))}
        </div>
        <Button onClick={save} disabled={saved}>
          ذخیره پیش‌نویس
        </Button>
      </div>

      <div className="mt-4 grid gap-4">
        <FloatingField label="عنوان صفحه" value={draft.title} onChange={(title) => update({ title })} />
        {mode === 'write' ? (
          <MarkdownEditor value={draft.markdown} onChange={(markdown) => update({ markdown })} />
        ) : (
          <StaticPage title={draft.title} markdown={draft.markdown} />
        )}
      </div>
    </>
  );
}
