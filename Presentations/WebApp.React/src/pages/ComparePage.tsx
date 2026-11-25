import { Link } from 'react-router-dom';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import { EmptyState, ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { formatMoney } from '../components/ui/Price';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { useCompare } from '../state/CompareProvider';

export function ComparePage() {
  const { ids, remove, clear } = useCompare();
  const products = useAsync(
    (signal) => (ids.length === 0 ? Promise.resolve([]) : Promise.all(ids.map((id) => getProduct(id, signal)))),
    [ids.join(',')]
  );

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
        <EmptyState title="محصولی برای مقایسه انتخاب نشده است." description="از کارت محصول، آیکن مقایسه را بزنید." />
      ) : null}
      {products.data && products.data.length > 0 ? (
        <>
          <div className="table-scroll">
            <table className="data-table compare-table">
              <thead>
                <tr>
                  <th>ویژگی</th>
                  {products.data.map((product) => (
                    <th key={product.id}>{product.name}</th>
                  ))}
                </tr>
              </thead>
              <tbody>
                <tr>
                  <th>قیمت</th>
                  {products.data.map((product) => (
                    <td key={product.id}>{formatMoney(product.price, product.currency)}</td>
                  ))}
                </tr>
                <tr>
                  <th>واحد</th>
                  {products.data.map((product) => (
                    <td key={product.id}>{product.unit}</td>
                  ))}
                </tr>
                <tr>
                  <th>موجودی</th>
                  {products.data.map((product) => (
                    <td key={product.id}>{product.available ? 'موجود' : 'ناموجود'}</td>
                  ))}
                </tr>
                <tr>
                  <th>حذف</th>
                  {products.data.map((product) => (
                    <td key={product.id}>
                      <button type="button" className="text-button" onClick={() => remove(product.id)}>حذف</button>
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
