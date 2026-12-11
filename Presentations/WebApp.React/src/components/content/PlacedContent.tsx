import { Link } from 'react-router-dom';
import { getPlacement } from '../../api/resources/content/actions/getPlacement';
import { useAsync } from '../../hooks/useAsync';
import { mediaUrl } from '../../lib/site';
import { contentPath } from '../../lib/publicPaths';

/**
 * Renders the published content pages an editor placed for one spot of the storefront
 * (home, product, about, contact). Empty placements render nothing at all.
 */
export function PlacedContent({
  placement,
  productId,
  title,
  limit = 3
}: {
  placement: 'Home' | 'Product' | 'About' | 'Contact' | 'Faq' | 'General';
  productId?: string;
  title: string;
  limit?: number;
}) {
  const data = useAsync((signal) => getPlacement(placement, productId, signal), [placement, productId]);
  const items = (data.data?.items ?? []).filter((page) => page.status === 2).slice(0, limit);
  if (items.length === 0) return null;

  return (
    <section className="section placed-content" aria-label={title}>
      <div className="section-heading">
        <h2>{title}</h2>
        <Link className="text-link" to="/about">
          دربارهٔ فروشگاه
        </Link>
      </div>
      <ul className="about-sections">
        {items.map((page) => (
          <li key={page.id}>
            <Link to={contentPath(page.kind, page.slug)}>
              {page.coverImageUrl ? (
                <img src={mediaUrl(page.coverImageUrl)} alt="" loading="lazy" decoding="async" width={320} height={200} />
              ) : null}
              <strong>{page.title}</strong>
              {page.summary ? <p>{page.summary}</p> : null}
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}
