import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';
import { absoluteUrl, mediaUrl, SITE } from '../../lib/site';
import { useSite } from '../../state/SiteProvider';

export interface SeoProps {
  title: string;
  description?: string | null;
  image?: string | null;
  type?: 'website' | 'product' | 'article' | 'profile';
  /** One graph or a list of graphs; each lands in its own ld+json script. */
  jsonLd?: Record<string, unknown> | Record<string, unknown>[] | null;
  noIndex?: boolean;
  /** Canonical path when the page has several addresses (paging, filters, tracking parameters). */
  canonicalPath?: string;
  publishedTime?: string | null;
  keywords?: string[];
}

type MetaKind = 'name' | 'property';

function upsertMeta(kind: MetaKind, key: string, content: string): void {
  const selector = `meta[${kind}="${key}"]`;
  let element = document.head.querySelector<HTMLMetaElement>(selector);
  if (!element) {
    element = document.createElement('meta');
    element.setAttribute(kind, key);
    document.head.appendChild(element);
  }
  element.setAttribute('content', content);
}

function dropMeta(kind: MetaKind, key: string): void {
  document.head.querySelector(`meta[${kind}="${key}"]`)?.remove();
}

function upsertLink(rel: string, href: string, extra: Record<string, string> = {}): void {
  const selector = `link[rel="${rel}"]${extra.hreflang ? `[hreflang="${extra.hreflang}"]` : ''}`;
  let link = document.head.querySelector<HTMLLinkElement>(selector);
  if (!link) {
    link = document.createElement('link');
    link.rel = rel;
    for (const [name, value] of Object.entries(extra)) link.setAttribute(name, value);
    document.head.appendChild(link);
  }
  link.href = href;
}

/**
 * Keeps the document head in sync with the route: title, description, canonical, robots,
 * Open Graph, Twitter card, hreflang and every JSON-LD graph the page declares.
 */
export function Seo({
  title,
  description,
  image,
  type = 'website',
  jsonLd,
  noIndex,
  canonicalPath,
  publishedTime,
  keywords
}: SeoProps) {
  const location = useLocation();
  const { settings } = useSite();
  const base = (settings?.canonicalBaseUrl?.trim() || '').replace(/\/+$/, '');
  const path = canonicalPath ?? location.pathname;
  const canonical = base ? `${base}${path.startsWith('/') ? path : `/${path}`}` : absoluteUrl(path);
  const socialImage = mediaUrl(image) ?? mediaUrl(settings?.openGraphImageUrl) ?? absoluteUrl(SITE.ogImage);
  const summary = description?.trim() || settings?.defaultMetaDescription?.trim() || SITE.defaultDescription;
  const keywordText = keywords && keywords.length > 0 ? keywords.join('، ') : '';

  useEffect(() => {
    document.title = title;

    upsertMeta('name', 'description', summary);
    upsertMeta(
      'name',
      'robots',
      noIndex
        ? 'noindex, nofollow'
        : 'index, follow, max-image-preview:large, max-snippet:-1, max-video-preview:-1'
    );
    if (keywordText) upsertMeta('name', 'keywords', keywordText);
    else dropMeta('name', 'keywords');

    upsertMeta('property', 'og:title', title);
    upsertMeta('property', 'og:description', summary);
    upsertMeta('property', 'og:type', type);
    upsertMeta('property', 'og:url', canonical);
    upsertMeta('property', 'og:site_name', SITE.name);
    upsertMeta('property', 'og:locale', SITE.locale);
    upsertMeta('property', 'og:image', socialImage);
    upsertMeta('property', 'og:image:alt', title);

    upsertMeta('name', 'twitter:card', SITE.twitterCard);
    upsertMeta('name', 'twitter:title', title);
    upsertMeta('name', 'twitter:description', summary);
    upsertMeta('name', 'twitter:image', socialImage);
    const handle = settings?.twitterHandle?.trim();
    if (handle) upsertMeta('name', 'twitter:site', handle.startsWith('@') ? handle : `@${handle}`);
    else dropMeta('name', 'twitter:site');

    if (publishedTime) {
      upsertMeta('property', 'article:published_time', publishedTime);
      upsertMeta('property', 'article:modified_time', publishedTime);
    } else {
      dropMeta('property', 'article:published_time');
      dropMeta('property', 'article:modified_time');
    }

    upsertLink('canonical', canonical);
    upsertLink('alternate', canonical, { hreflang: SITE.language });
    upsertLink('alternate', canonical, { hreflang: 'x-default' });

    for (const script of Array.from(document.head.querySelectorAll('script[data-seo-jsonld]'))) script.remove();
    const graphs = jsonLd ? (Array.isArray(jsonLd) ? jsonLd : [jsonLd]) : [];
    graphs.forEach((graph, index) => {
      const script = document.createElement('script');
      script.type = 'application/ld+json';
      script.dataset.seoJsonld = 'true';
      script.id = `seo-jsonld-${index}`;
      script.textContent = JSON.stringify(graph);
      document.head.appendChild(script);
    });
  }, [title, summary, socialImage, type, jsonLd, noIndex, canonical, publishedTime, keywordText, settings?.twitterHandle]);

  return null;
}
