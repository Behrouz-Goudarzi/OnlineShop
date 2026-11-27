// skill: static-pages
// Long-form page with a table of contents built from the real h2 headings, a sticky rail on
// desktop, aria-current on the active section, and print rules that drop the chrome.
import { useEffect, useMemo, useRef, useState } from 'react';
import Markdown from 'react-markdown';
import rehypeSanitize from 'rehype-sanitize';
import { cn } from '../../lib/cn';

interface StaticPageProps {
  title: string;
  intro?: string;
  markdown: string;
}

function slugify(text: string): string {
  return text.trim().replace(/\s+/g, '-').replace(/[^\p{L}\p{N}-]/gu, '');
}

export function StaticPage({ title, intro, markdown }: StaticPageProps) {
  const body = useRef<HTMLDivElement>(null);
  const [active, setActive] = useState('');

  const sections = useMemo(
    () =>
      markdown
        .split('\n')
        .filter((line) => line.startsWith('## '))
        .map((line) => {
          const text = line.slice(3).trim();
          return { id: slugify(text), title: text };
        }),
    [markdown]
  );

  useEffect(() => {
    const root = body.current;
    if (!root || sections.length < 3) return;
    const observer = new IntersectionObserver(
      (entries) => {
        const visible = entries
          .filter((entry) => entry.isIntersecting)
          .sort((a, b) => a.boundingClientRect.top - b.boundingClientRect.top)[0];
        if (visible) setActive(visible.target.id);
      },
      { rootMargin: '-96px 0px -60% 0px', threshold: [0, 1] }
    );
    root.querySelectorAll('h2').forEach((heading) => observer.observe(heading));
    return () => observer.disconnect();
  }, [sections.length, markdown]);

  return (
    <div className="mx-auto grid max-w-6xl gap-8 px-4 py-8 lg:grid-cols-[260px_1fr]">
      {sections.length >= 3 ? (
        <nav aria-label="فهرست مطالب" className="print:hidden lg:sticky lg:top-28 lg:self-start">
          <details open className="rounded-card border border-line bg-surface p-4">
            <summary className="min-h-12 cursor-pointer text-sm font-semibold text-ink">فهرست مطالب</summary>
            <ul className="mt-2 grid gap-1">
              {sections.map((section) => (
                <li key={section.id}>
                  <a
                    href={`#${section.id}`}
                    aria-current={active === section.id ? 'true' : undefined}
                    className={cn(
                      'flex min-h-12 items-center rounded-control px-3 text-sm transition-colors duration-150 motion-reduce:transition-none',
                      active === section.id ? 'bg-primary/12 font-semibold text-primary' : 'text-ink hover:text-primary'
                    )}
                  >
                    {section.title}
                  </a>
                </li>
              ))}
            </ul>
          </details>
        </nav>
      ) : null}

      <article className="min-w-0">
        <h1 className="text-2xl font-bold text-ink">{title}</h1>
        {intro ? <p className="mt-2 text-sm leading-7 text-muted">{intro}</p> : null}
        <div ref={body} className="mt-6 grid gap-4 print:text-black">
          <Markdown
            rehypePlugins={[rehypeSanitize]}
            components={{
              h2: (props) => {
                const { node, children, ...rest } = props;
                void node;
                return (
                  <h2
                    id={slugify(String(children))}
                    className="mt-8 scroll-mt-28 break-inside-avoid text-xl font-bold text-ink"
                    {...rest}
                  >
                    {children}
                  </h2>
                );
              },
              h3: (props) => {
                const { node, ...rest } = props;
                void node;
                return <h3 className="mt-6 text-base font-semibold text-ink" {...rest} />;
              },
              p: (props) => {
                const { node, ...rest } = props;
                void node;
                return <p dir="auto" className="leading-8 text-ink" {...rest} />;
              },
              a: (props) => {
                const { node, ...rest } = props;
                void node;
                return <a className="text-primary underline" {...rest} />;
              },
              ul: (props) => {
                const { node, ...rest } = props;
                void node;
                return <ul className="list-disc ps-6 leading-8 text-ink" {...rest} />;
              },
              ol: (props) => {
                const { node, ...rest } = props;
                void node;
                return <ol className="list-decimal ps-6 leading-8 text-ink" {...rest} />;
              }
            }}
          >
            {markdown}
          </Markdown>
        </div>
      </article>
    </div>
  );
}

export function FaqList({ items }: { items: Array<{ question: string; answer: string }> }) {
  return (
    <div className="grid gap-2">
      {items.map((item) => (
        <details key={item.question} className="rounded-card border border-line bg-surface p-4">
          <summary className="flex min-h-12 cursor-pointer items-center justify-between gap-3 text-sm font-semibold text-ink">
            {item.question}
          </summary>
          <p dir="auto" className="mt-2 leading-8 text-ink">
            {item.answer}
          </p>
        </details>
      ))}
    </div>
  );
}
