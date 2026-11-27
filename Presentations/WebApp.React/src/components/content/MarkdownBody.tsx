// skill: markdown-editor - the Markdown renderer lives in its own chunk so the storefront
// shell does not pay for it on pages that still hold HTML content.
import Markdown from 'react-markdown';
import rehypeSanitize from 'rehype-sanitize';
import { mediaUrl } from '../../lib/site';

export default function MarkdownBody({ value }: { value: string }) {
  return (
    <Markdown
      rehypePlugins={[rehypeSanitize]}
      components={{
        img: (props) => {
          const { node, src, alt, ...rest } = props;
          void node;
          return (
            <img
              src={mediaUrl(typeof src === 'string' ? src : undefined)}
              alt={alt ?? ''}
              loading="lazy"
              decoding="async"
              {...rest}
            />
          );
        },
        a: (props) => {
          const { node, href, children, ...rest } = props;
          void node;
          const external = typeof href === 'string' && /^https?:/i.test(href);
          return (
            <a href={href} {...(external ? { target: '_blank', rel: 'noreferrer' } : null)} {...rest}>
              {children}
            </a>
          );
        }
      }}
    >
      {value}
    </Markdown>
  );
}
