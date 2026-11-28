// skill: card-layout-system - a quiet rail; it hides itself until there is more than one
// product to remember, so a first-time visitor never sees an empty shelf.
import { Link } from 'react-router-dom';
import { useRecentlyViewed } from '../../hooks/useRecentlyViewed';
import { ProductGrid } from './ProductGrid';

export function RecentlyViewed({ excludeId }: { excludeId?: string }) {
  const items = useRecentlyViewed().filter((product) => product.id !== excludeId);
  if (items.length < 2) return null;

  return (
    <section className="section" aria-labelledby="recently-viewed-title">
      <div className="section-heading">
        <h2 id="recently-viewed-title">اخیراً دیده‌اید</h2>
        <Link className="text-link" to="/search">همه محصولات</Link>
      </div>
      <ProductGrid products={items} />
    </section>
  );
}
