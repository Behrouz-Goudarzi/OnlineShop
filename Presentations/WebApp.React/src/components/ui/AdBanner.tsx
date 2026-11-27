import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Advertisement } from '../../api/types';
import { listAdvertisements } from '../../api/resources/advertising/actions/listAdvertisements';
import { trackClick } from '../../api/resources/advertising/actions/trackClick';
import { trackImpression } from '../../api/resources/advertising/actions/trackImpression';
import { mediaUrl } from '../../lib/site';

function safeTarget(url: string): { href: string; external: boolean } | null {
  const value = url?.trim();
  if (!value) return null;
  if (value.startsWith('/') && !value.startsWith('//')) return { href: value, external: false };
  try {
    const parsed = new URL(value);
    if (parsed.protocol !== 'https:' && parsed.protocol !== 'http:') return null;
    return { href: parsed.toString(), external: true };
  } catch {
    return null;
  }
}

/** One advertising placement; impressions and clicks are reported to the API. */
export function AdBanner({ placement, productId }: { placement: number; productId?: string }) {
  const [ads, setAds] = useState<Advertisement[]>([]);

  useEffect(() => {
    const controller = new AbortController();
    listAdvertisements({ placement, productId }, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return;
        setAds(items);
        for (const item of items) void trackImpression(item.id).catch(() => undefined);
      })
      .catch(() => setAds([]));
    return () => controller.abort();
  }, [placement, productId]);

  const ad = ads[0];
  if (!ad) return null;

  const target = safeTarget(ad.targetUrl);
  if (!target) return null;
  const content = (
    <>
      {ad.imageUrl ? <img src={mediaUrl(ad.imageUrl)} alt={ad.title} loading="lazy" decoding="async" /> : null}
      <div>
        <strong>{ad.title}</strong>
        {ad.description ? <p>{ad.description}</p> : null}
        {ad.requireDisclosure ? <small>حمایت‌شده</small> : null}
      </div>
    </>
  );

  const onClick = () => void trackClick(ad.id).catch(() => undefined);

  return target.external ? (
    <a className="ad-banner" href={target.href} target="_blank" rel="noopener noreferrer sponsored" onClick={onClick}>
      {content}
    </a>
  ) : (
    <Link className="ad-banner" to={target.href} onClick={onClick}>
      {content}
    </Link>
  );
}
