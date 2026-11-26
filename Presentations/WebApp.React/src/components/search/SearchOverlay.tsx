import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { useAsync } from '../../hooks/useAsync';
import { mainLinks } from '../../navigation/links';
import { SearchSuggest } from './SearchSuggest';

export type SearchOrigin = 'header' | 'bottom';

interface SearchOverlayApi {
  open: (origin?: SearchOrigin) => void;
  close: () => void;
}

const SearchOverlayContext = createContext<SearchOverlayApi | null>(null);

/**
 * skill: input-fields + page-transitions
 * One full-screen search for the whole storefront. The header opens it from the top,
 * the mobile bar opens it from the bottom, so the motion always starts where the tap was.
 */
export function SearchOverlayProvider({ children }: { children: ReactNode }) {
  const [origin, setOrigin] = useState<SearchOrigin | null>(null);

  const open = useCallback((next: SearchOrigin = 'header') => setOrigin(next), []);
  const close = useCallback(() => setOrigin(null), []);
  const api = useMemo<SearchOverlayApi>(() => ({ open, close }), [open, close]);

  return (
    <SearchOverlayContext.Provider value={api}>
      {children}
      {origin ? <SearchOverlay origin={origin} onClose={close} /> : null}
    </SearchOverlayContext.Provider>
  );
}

export function useSearchOverlay(): SearchOverlayApi {
  const context = useContext(SearchOverlayContext);
  if (!context) throw new Error('useSearchOverlay must be used inside SearchOverlayProvider.');
  return context;
}

function SearchOverlay({ origin, onClose }: { origin: SearchOrigin; onClose: () => void }) {
  const navigate = useNavigate();
  const location = useLocation();
  const panelRef = useRef<HTMLDivElement | null>(null);
  const categories = useAsync((signal) => listCategories(signal), []);
  const startedAt = useRef(location.pathname + location.search);

  // A suggestion opens a product or a category; the overlay must not stay on top of it.
  useEffect(() => {
    if (location.pathname + location.search !== startedAt.current) onClose();
  }, [location.pathname, location.search, onClose]);

  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const input = panelRef.current?.querySelector<HTMLInputElement>('input[type="search"]');
    input?.focus();

    function onKey(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        event.preventDefault();
        onClose();
      }
    }
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('keydown', onKey);
      document.body.style.overflow = previousOverflow;
      previous?.focus();
    };
  }, [onClose]);

  function go(term: string) {
    const query = term.trim();
    if (!query) return;
    onClose();
    navigate(`/search?q=${encodeURIComponent(query)}`);
  }

  return (
    <div className={`search-overlay search-overlay-${origin}`} role="dialog" aria-modal="true" aria-label="جست‌وجو در فروشگاه">
      <button type="button" className="search-overlay-backdrop" onClick={onClose} aria-label="بستن جست‌وجو" tabIndex={-1} />
      <div className="search-overlay-panel" ref={panelRef}>
        <header className="search-overlay-head">
          <div>
            <p className="eyebrow">جست‌وجو در فروشگاه</p>
            <h2>دنبال چه چیزی هستید؟</h2>
          </div>
          <button type="button" className="icon-button" onClick={onClose} aria-label="بستن جست‌وجو">
            ✕
          </button>
        </header>

        <div className="search-overlay-field">
          <SearchSuggest variant="page" autoFocus onSearch={go} />
        </div>

        <section className="search-overlay-section" aria-labelledby="search-quick-categories">
          <h3 id="search-quick-categories">دسته‌های پرطرفدار</h3>
          <div className="search-chip-row">
            {(categories.data ?? []).slice(0, 8).map((category) => (
              <Link
                key={category.id}
                className="search-chip"
                to={`/categories/${encodeURIComponent(category.id)}`}
                onClick={onClose}
              >
                {category.name}
              </Link>
            ))}
            {categories.loading ? <span className="muted">در حال بارگذاری دسته‌ها…</span> : null}
          </div>
        </section>

        <section className="search-overlay-section" aria-labelledby="search-quick-links">
          <h3 id="search-quick-links">دسترسی سریع</h3>
          <ul className="search-quick-links">
            {mainLinks.slice(0, 6).map((link) => (
              <li key={link.to}>
                <Link to={link.to} onClick={onClose}>
                  <span aria-hidden="true">{link.icon}</span>
                  <span>
                    <strong>{link.label}</strong>
                    {link.hint ? <small>{link.hint}</small> : null}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      </div>
    </div>
  );
}
