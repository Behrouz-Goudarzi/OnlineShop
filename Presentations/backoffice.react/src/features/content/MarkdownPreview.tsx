import Markdown from 'react-markdown';
import rehypeSanitize from 'rehype-sanitize';
import styles from './ContentPage.module.css';

/**
 * Sanitised Markdown preview. Raw HTML never renders because react-markdown escapes it
 * and rehype-sanitize strips anything left; javascript: links are dropped by the default
 * URL transform.
 */
export function MarkdownPreview({ value }: { value: string }) {
  return (
    <div className={styles.markdown} dir="rtl">
      <Markdown rehypePlugins={[rehypeSanitize]}>{value}</Markdown>
    </div>
  );
}
