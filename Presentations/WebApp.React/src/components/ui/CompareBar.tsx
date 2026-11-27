// skill: image-actions
// Sticky compare bar: appears with at least one item, announces the count, and sits above
// the floating mobile bar so it never covers the navigation.
import { Link, useLocation } from 'react-router-dom';
import { useCompare } from '../../state/CompareProvider';

export function CompareBar() {
  const { ids, clear } = useCompare();
  const location = useLocation();

  // The product page already shows the compare state on the picture and has its own sticky
  // buy bar, so the bar stays out of the way there.
  if (ids.length === 0) return null;
  if (location.pathname.startsWith('/compare') || location.pathname.startsWith('/products/')) return null;

  return (
    <div className="glass-dense fixed inset-x-3 bottom-28 z-40 flex items-center justify-between gap-3 rounded-card p-3 md:bottom-4 md:inset-x-auto md:end-4 md:min-w-80">
      <p className="text-sm text-ink" aria-live="polite">
        {ids.length} محصول در مقایسه
      </p>
      <div className="flex gap-2">
        <button
          type="button"
          onClick={clear}
          className="min-h-12 rounded-control px-4 text-sm text-ink hover:text-danger focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
        >
          پاک کردن
        </button>
        <Link
          to="/compare"
          className="inline-flex min-h-12 items-center rounded-control bg-primary px-4 text-sm font-semibold text-on-primary transition-colors duration-150 hover:bg-primary-strong focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 focus-visible:ring-offset-bg motion-reduce:transition-none"
        >
          مقایسه
        </Link>
      </div>
    </div>
  );
}
