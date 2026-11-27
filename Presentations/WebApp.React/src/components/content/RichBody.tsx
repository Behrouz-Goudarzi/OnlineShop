// skill: markdown-editor - content pages are written in Markdown in the admin editor and
// saved as Markdown. Pages saved before the editor existed hold raw HTML, so the body is
// rendered through the matching pipeline: sanitised HTML for the old ones, sanitised
// Markdown for the new ones. The Markdown renderer is loaded only when a page needs it.
import { lazy, Suspense } from 'react';
import { sanitizeHtml } from '../../lib/sanitizeHtml';

const MarkdownBody = lazy(() => import('./MarkdownBody'));

const looksLikeHtml = (value: string) => /^\s*</.test(value) && value.includes('>');

export function RichBody({ body, className }: { body?: string | null; className?: string }) {
  const value = (body ?? '').trim();
  if (!value) return null;

  if (looksLikeHtml(value)) {
    return <div className={className} dangerouslySetInnerHTML={{ __html: sanitizeHtml(value) }} />;
  }

  return (
    <div className={className}>
      <Suspense fallback={<p className="muted">در حال آماده‌سازی متن…</p>}>
        <MarkdownBody value={value} />
      </Suspense>
    </div>
  );
}
