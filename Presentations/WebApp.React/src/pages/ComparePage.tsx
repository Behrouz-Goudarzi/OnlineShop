import { useEffect, useRef } from 'react';
import { Link } from 'react-router-dom';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import { errorMessage } from '../api/errors';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { useCompare } from '../state/CompareProvider';
import type { Product } from '../api/types';

type CompareProductResult = { id: string; product: Product | null; error?: string };

export function ComparePage() {
  const { ids, remove, clear } = useCompare();
  const loadedProducts = useRef(new Map<string, Product>());
  const removeButtons = useRef(new Map<string, HTMLButtonElement>());
  const emptyStateTitle = useRef<HTMLHeadingElement>(null);
  const focusAfterRemove = useRef<string | null | undefined>(undefined);
  const products = useAsync(
    async (signal): Promise<CompareProductResult[]> => {
      if (ids.length === 0) {
        loadedProducts.current.clear();
        return [];
      }
      for (const id of loadedProducts.current.keys()) {
        if (!ids.includes(id)) loadedProducts.current.delete(id);
      }
      const results = await Promise.allSettled(ids.map((id) =>
        loadedProducts.current.has(id)
          ? Promise.resolve(loadedProducts.current.get(id)!)
          : getProduct(id, signal)
      ));
      return results.map((result, index) => {
        const id = ids[index]!;
        if (result.status === 'rejected') return { id, product: null, error: errorMessage(result.reason) };
        if (!signal.aborted) loadedProducts.current.set(id, result.value);
        return { id, product: result.value };
      });
    },
    [ids.join(',')]
  );

  useEffect(() => {
    const targetId = focusAfterRemove.current;
    if (targetId === undefined) return;

    if (targetId && ids.includes(targetId)) {
      focusAfterRemove.current = undefined;
      removeButtons.current.get(targetId)?.focus();
      return;
    }

    if (ids.length === 0) {
      if (products.loading) return;
      const title = emptyStateTitle.current;
      if (title) {
        title.tabIndex = -1;
        title.focus();
      }
      return;
    }
    focusAfterRemove.current = undefined;
  }, [ids, products.loading]);

  function removeProduct(id: string) {
    const index = ids.indexOf(id);
    focusAfterRemove.current = ids[index + 1] ?? ids[index - 1] ?? null;
    remove(id);
  }

  return (
    <>
      <Seo title="مقایسه محصولات | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">انتخاب آگاهانه</p>
        <h1>مقایسه محصولات</h1>
        <p>حداکثر چهار محصول را کنار هم ببینید.</p>
      </header>

      {products.loading ? <PageSkeleton rows={3} /> : null}
      {products.error ? <ErrorState message={products.error} onRetry={products.reload} /> : null}
      {!products.loading && ids.length === 0 ? (
        <div className="state-panel state-panel-empty">
          <h2
            ref={(heading) => {
              emptyStateTitle.current = heading;
              if (heading && focusAfterRemove.current === null) {
                heading.tabIndex = -1;
                heading.focus();
              }
            }}
          >
            محصولی برای مقایسه انتخاب نشده است.
          </h2>
          <p>از کارت محصول، آیکن مقایسه را بزنید.</p>
        </div>
      ) : null}
      {products.data && products.data.length > 0 ? (
        <>
          <div className="table-scroll">
            <table className="data-table compare-table">
              <thead>
                <tr>
                  <th scope="col">ویژگی</th>
                  {products.data.map(({ id, product, error }) => (
                    <th key={id} scope="col">
                      {product ? product.name : <div role="alert">
                        <p>بارگیری کالای {id} برای مقایسه ناموفق بود.</p>
                        {error ? <p>{error}</p> : null}
                      </div>}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                <tr>
                  <th scope="row">قیمت</th>
                  {products.data.map(({ id, product }) => (
                    <td key={id}>{product ? formatMoney(product.price, product.currency) : '—'}</td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">واحد</th>
                  {products.data.map(({ id, product }) => (
                    <td key={id}>{product?.unit ?? '—'}</td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">موجودی</th>
                  {products.data.map(({ id, product }) => (
                    <td key={id}>{product ? (product.available ? 'موجود' : 'ناموجود') : '—'}</td>
                  ))}
                </tr>
                <tr>
                  <th scope="row">حذف</th>
                  {products.data.map(({ id }) => (
                    <td key={id}>
                      <button
                        ref={(button) => {
                          if (button) removeButtons.current.set(id, button);
                          else removeButtons.current.delete(id);
                        }}
                        type="button"
                        className="text-button"
                        onClick={() => removeProduct(id)}
                      >
                        حذف
                      </button>
                    </td>
                  ))}
                </tr>
              </tbody>
            </table>
          </div>
          <div className="hero-actions">
            <button type="button" className="button button-secondary" onClick={clear}>پاک کردن مقایسه</button>
            <Link className="button button-primary" to="/search">افزودن محصول دیگر</Link>
          </div>
        </>
      ) : null}
    </>
  );
}
