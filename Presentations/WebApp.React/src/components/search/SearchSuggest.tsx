// skill: input-fields - search with live suggestions, keyboard navigation and recent queries.
import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent as ReactKeyboardEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { Category, Product } from '../../api/types';
import { productDetailPath } from '../../lib/productUrl';
import { categoryPath } from '../../lib/publicPaths';
import { Icon, type IconName } from '../../icons/Icon';

const RECENT_KEY = 'shop:recent-searches';
const MAX_RECENT = 5;

function readRecent(): string[] {
  try {
    const raw = window.localStorage.getItem(RECENT_KEY);
    const parsed = raw ? (JSON.parse(raw) as unknown) : [];
    return Array.isArray(parsed) ? parsed.filter((item): item is string => typeof item === 'string').slice(0, MAX_RECENT) : [];
  } catch {
    return [];
  }
}

function writeRecent(term: string): void {
  const next = [term, ...readRecent().filter((item) => item !== term)].slice(0, MAX_RECENT);
  try {
    window.localStorage.setItem(RECENT_KEY, JSON.stringify(next));
  } catch {
    // Storage can be blocked in private mode; suggestions still work without history.
  }
}

type Option =
  | { kind: 'product'; id: string; label: string; hint?: string | null; href: string }
  | { kind: 'category'; id: string; label: string; hint?: string | null; href: string }
  | { kind: 'recent'; id: string; label: string; hint?: string | null; href: string }
  | { kind: 'all'; id: string; label: string; hint?: string | null; href: string };

const kindIcon: Record<Option['kind'], IconName> = {
  product: 'Box',
  category: 'Basket',
  recent: 'Recent',
  all: 'Search'
};

interface SearchSuggestProps {
  /** 'header' navigates on submit; 'page' hands the term to the caller. */
  variant?: 'header' | 'page';
  initialValue?: string;
  onSearch?: (term: string) => void;
  autoFocus?: boolean;
}

export function SearchSuggest({ variant = 'header', initialValue = '', onSearch, autoFocus }: SearchSuggestProps) {
  const navigate = useNavigate();
  const listId = useId();
  const wrapper = useRef<HTMLDivElement | null>(null);
  const [term, setTerm] = useState(initialValue);
  const [open, setOpen] = useState(false);
  const [active, setActive] = useState(-1);
  const [products, setProducts] = useState<Product[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [recent, setRecent] = useState<string[]>([]);

  useEffect(() => setTerm(initialValue), [initialValue]);

  useEffect(() => {
    if (!open) return;
    setRecent(readRecent());
    if (categories.length > 0) return;
    const controller = new AbortController();
    listCategories(controller.signal)
      .then(setCategories)
      .catch(() => setCategories([]));
    return () => controller.abort();
  }, [open, categories.length]);

  // Debounced product lookup: one request per pause, never one per keystroke.
  useEffect(() => {
    const query = term.trim();
    if (query.length < 2) {
      setProducts([]);
      return;
    }
    const controller = new AbortController();
    let isCurrent = true;
    const timer = window.setTimeout(() => {
      listProducts({ search: query, pageSize: 6 }, controller.signal)
        .then((page) => {
          if (isCurrent) setProducts(page.items);
        })
        .catch(() => {
          if (isCurrent) setProducts([]);
        });
    }, 220);
    return () => {
      isCurrent = false;
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [term]);

  useEffect(() => {
    function onPointerDown(event: MouseEvent) {
      if (!wrapper.current?.contains(event.target as Node)) setOpen(false);
    }
    document.addEventListener('mousedown', onPointerDown);
    return () => document.removeEventListener('mousedown', onPointerDown);
  }, []);

  const options = useMemo<Option[]>(() => {
    const query = term.trim();
    if (query.length < 2) {
      return recent.map((item) => ({ kind: 'recent' as const, id: `recent-${item}`, label: item, href: `/search?q=${encodeURIComponent(item)}` }));
    }

    const matchedCategories = categories
      .filter((category) => category.name.includes(query))
      .slice(0, 3)
      .map<Option>((category) => ({
        kind: 'category',
        id: `category-${category.id}`,
        label: category.name,
        hint: 'دسته‌بندی',
        href: categoryPath(category)
      }));

    const matchedProducts = products.slice(0, 6).map<Option>((product) => ({
      kind: 'product',
      id: `product-${product.id}`,
      label: product.name,
      hint: product.available ? product.unit : 'ناموجود',
      href: productDetailPath(product)
    }));

    return [
      ...matchedCategories,
      ...matchedProducts,
      { kind: 'all', id: 'all', label: `دیدن همهٔ نتایج «${query}»`, href: `/search?q=${encodeURIComponent(query)}` }
    ];
  }, [term, recent, categories, products]);

  function submit(value: string) {
    const query = value.trim();
    if (!query) return;
    writeRecent(query);
    setOpen(false);
    setActive(-1);
    if (variant === 'page' && onSearch) onSearch(query);
    else navigate(`/search?q=${encodeURIComponent(query)}`);
  }

  function choose(option: Option) {
    if (option.kind === 'recent' || option.kind === 'all') {
      const query = option.kind === 'all' ? term.trim() : option.label;
      writeRecent(query);
      setOpen(false);
      if (variant === 'page' && onSearch) onSearch(query);
      else navigate(option.href);
      return;
    }
    writeRecent(term.trim() || option.label);
    setOpen(false);
    navigate(option.href);
  }

  function onKeyDown(event: ReactKeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Enter' && event.nativeEvent.isComposing) {
      event.preventDefault();
      return;
    }

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      setOpen(true);
      setActive((current) => Math.min(current + 1, options.length - 1));
    } else if (event.key === 'ArrowUp') {
      event.preventDefault();
      setActive((current) => Math.max(current - 1, -1));
    } else if (event.key === 'Enter') {
      if (open && active >= 0 && options[active]) {
        event.preventDefault();
        choose(options[active]);
      }
    } else if (event.key === 'Escape') {
      setOpen(false);
      setActive(-1);
    }
  }

  const expanded = open && options.length > 0;

  return (
    <div className={`search-suggest ${variant}`} ref={wrapper}>
      <form
        role="search"
        onSubmit={(event) => {
          event.preventDefault();
          submit(term);
        }}
      >
        <label className="visually-hidden" htmlFor={`${listId}-input`}>
          جست‌وجو در فروشگاه
        </label>
        <input
          id={`${listId}-input`}
          type="search"
          value={term}
          autoFocus={autoFocus}
          placeholder="جست‌وجوی محصول، مثلاً عدس یا زعفران"
          autoComplete="off"
          role="combobox"
          aria-expanded={expanded}
          aria-controls={`${listId}-list`}
          aria-autocomplete="list"
          aria-activedescendant={expanded && active >= 0 ? `${listId}-option-${active}` : undefined}
          onChange={(event) => {
            setTerm(event.target.value);
            setOpen(true);
            setActive(-1);
          }}
          onFocus={() => setOpen(true)}
          onKeyDown={onKeyDown}
        />
        <button type="submit" className="search-submit" aria-label="جست‌وجو">
          <Icon name="Search" size={20} />
        </button>
      </form>

      {expanded ? (
        <ul id={`${listId}-list`} role="listbox" className="search-suggest-list" aria-label="پیشنهادهای جست‌وجو">
          {options.map((option, index) => (
            <li
              key={option.id}
              id={`${listId}-option-${index}`}
              role="option"
              aria-selected={index === active}
              className={index === active ? 'is-active' : undefined}
              onMouseEnter={() => setActive(index)}
              onMouseDown={(event) => {
                event.preventDefault();
                choose(option);
              }}
            >
              <span className="search-suggest-icon" aria-hidden="true">
                <Icon name={kindIcon[option.kind] ?? 'Search'} size={20} />
              </span>
              <span className="search-suggest-label">{option.label}</span>
              {option.hint ? <small>{option.hint}</small> : null}
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  );
}
