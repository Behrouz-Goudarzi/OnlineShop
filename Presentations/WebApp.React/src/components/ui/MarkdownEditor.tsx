// skill: markdown-editor
// Toolbar + edit/preview over a sanitised renderer. No dangerouslySetInnerHTML and no raw
// HTML from input; the selection survives every shortcut.
import { useRef, useState } from 'react';
import Markdown from 'react-markdown';
import rehypeSanitize from 'rehype-sanitize';
import { Icon, type IconName } from '../../icons/Icon';
import { cn } from '../../lib/cn';

interface Tool {
  icon: IconName;
  label: string;
  before: string;
  after?: string;
  shortcut?: string;
}

const tools: Tool[] = [
  { icon: 'Bold', label: 'درشت', before: '**', after: '**', shortcut: 'Ctrl+B' },
  { icon: 'Italic', label: 'مورب', before: '_', after: '_', shortcut: 'Ctrl+I' },
  { icon: 'Heading', label: 'سرتیتر', before: '## ' },
  { icon: 'List', label: 'فهرست', before: '- ' },
  { icon: 'Link', label: 'پیوند', before: '[', after: '](https://)', shortcut: 'Ctrl+K' },
  { icon: 'Image', label: 'تصویر', before: '![', after: '](/Uploads/)' },
  { icon: 'Quote', label: 'نقل قول', before: '> ' },
  { icon: 'Code', label: 'کد', before: '`', after: '`' }
];

interface MarkdownEditorProps {
  value: string;
  onChange: (next: string) => void;
  label?: string;
}

export function MarkdownEditor({ value, onChange, label = 'متن صفحه' }: MarkdownEditorProps) {
  const area = useRef<HTMLTextAreaElement>(null);
  const [mode, setMode] = useState<'edit' | 'preview'>('edit');

  function wrap(before: string, after = '') {
    const element = area.current;
    if (!element) return;
    const start = element.selectionStart;
    const end = element.selectionEnd;
    const selected = value.slice(start, end);
    onChange(`${value.slice(0, start)}${before}${selected}${after}${value.slice(end)}`);
    requestAnimationFrame(() => {
      element.focus();
      element.setSelectionRange(start + before.length, start + before.length + selected.length);
    });
  }

  return (
    <div className="grid gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div role="group" aria-label="ابزارهای قالب‌بندی" className="flex flex-wrap gap-1">
          {tools.map((tool) => (
            <button
              key={tool.label}
              type="button"
              aria-label={tool.label}
              title={tool.shortcut ? `${tool.label} (${tool.shortcut})` : tool.label}
              onClick={() => wrap(tool.before, tool.after)}
              className="grid h-12 w-12 place-items-center rounded-control border border-control bg-surface text-ink transition-colors duration-150 hover:border-primary hover:text-primary focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary motion-reduce:transition-none"
            >
              <Icon name={tool.icon} size={20} />
            </button>
          ))}
        </div>
        <div role="tablist" aria-label="حالت ویرایش" className="neu-raised flex rounded-control bg-surface p-1">
          {(['edit', 'preview'] as const).map((item) => (
            <button
              key={item}
              type="button"
              role="tab"
              aria-selected={mode === item}
              onClick={() => setMode(item)}
              className={cn(
                'min-h-10 rounded-control px-4 text-sm transition-colors duration-150 motion-reduce:transition-none',
                mode === item ? 'bg-primary text-on-primary' : 'text-ink hover:text-primary'
              )}
            >
              {item === 'edit' ? 'ویرایش' : 'پیش‌نمایش'}
            </button>
          ))}
        </div>
      </div>

      {mode === 'edit' ? (
        <textarea
          ref={area}
          aria-label={label}
          dir="rtl"
          value={value}
          onChange={(event) => onChange(event.target.value)}
          onKeyDown={(event) => {
            if (!(event.ctrlKey || event.metaKey)) return;
            const key = event.key.toLowerCase();
            const tool = key === 'b' ? tools[0] : key === 'i' ? tools[1] : key === 'k' ? tools[4] : undefined;
            if (!tool) return;
            event.preventDefault();
            wrap(tool.before, tool.after);
          }}
          className="glass-scrollbar min-h-72 w-full resize-y rounded-control border border-control bg-surface p-4 text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
        />
      ) : (
        <div className="glass-scrollbar max-h-96 overflow-auto rounded-control border border-line bg-surface p-6">
          <Markdown
            rehypePlugins={[rehypeSanitize]}
            components={{
              p: (props) => {
                const { node, ...rest } = props;
                void node;
                return <p dir="auto" className="mb-4 leading-8" {...rest} />;
              },
              a: (props) => {
                const { node, ...rest } = props;
                void node;
                return <a className="text-primary underline" {...rest} />;
              },
              img: (props) => {
                const { node, ...rest } = props;
                void node;
                return <img loading="lazy" decoding="async" className="rounded-control" alt={rest.alt ?? ''} {...rest} />;
              }
            }}
          >
            {value}
          </Markdown>
        </div>
      )}
    </div>
  );
}
