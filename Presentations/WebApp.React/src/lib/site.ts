import { API_BASE_URL, APP_NAME } from '../api/config';

/**
 * One place for everything a crawler or an answer engine reads: the public origin, the brand,
 * the default description and the social profile list.
 * VITE_SITE_URL must be the production origin (for example https://hobootein.ir) so canonical
 * links and the sitemap never point at a preview host.
 */
export const SITE_URL = (import.meta.env.VITE_SITE_URL ?? (typeof window === 'undefined' ? '' : window.location.origin)).replace(/\/+$/, '');

export const SITE = {
  name: APP_NAME,
  legalName: APP_NAME,
  locale: 'fa_IR',
  language: 'fa-IR',
  direction: 'rtl',
  defaultTitle: `${APP_NAME} | خرید آنلاین حبوبات، خشکبار و ادویه`,
  defaultDescription:
    'فروشگاه اینترنتی حبوبات، خواربار، خشکبار و ادویه‌جات؛ خرید گرمی و کیلویی با قیمت شفاف، ارسال به سراسر ایران و دستور پخت‌های گام‌به‌گام.',
  shortDescription: 'حبوبات، خشکبار، ادویه‌جات و خواربار تازه با ارسال سریع.',
  themeColor: '#4d7c3a',
  logo: '/icons/icon-512.png',
  ogImage: '/icons/og-cover.png',
  twitterCard: 'summary_large_image',
  /** Only real, owned profiles belong here; an empty list is better than a guessed handle. */
  socialProfiles: [] as string[]
} as const;

/** Absolute URL for a route, used by canonical, Open Graph and JSON-LD. */
export function absoluteUrl(path = '/'): string {
  const clean = path.startsWith('/') ? path : `/${path}`;
  return `${SITE_URL}${clean}`;
}

/**
 * Media is stored as a root-relative path (`/Uploads/...`) so the same catalog works on every host.
 * The storefront runs on its own origin, so those paths are resolved against the API origin here.
 * Absolute URLs (what the admin uploader returns) pass through untouched.
 */
export function mediaUrl(url?: string | null): string | undefined {
  const value = url?.trim();
  if (!value) return undefined;
  return value.startsWith('/') ? `${API_BASE_URL}${value}` : value;
}

/** schema.org wants an ISO 4217 code; the API stores Toman for the Iranian market. */
export function schemaMoney(amount: number, currency: string): { price: number; priceCurrency: string } {
  return currency === 'TOM'
    ? { price: Math.round(amount * 10), priceCurrency: 'IRR' }
    : { price: amount, priceCurrency: currency || 'IRR' };
}

export function currencyTitle(currency: string): string {
  return currency === 'TOM' ? 'تومان' : currency === 'IRR' ? 'ریال' : currency;
}
