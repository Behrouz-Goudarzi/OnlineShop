import { useEffect, useMemo, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { addComment } from '../api/resources/comments/actions/addComment';
import { listComments } from '../api/resources/comments/actions/listComments';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listStoriesByProduct } from '../api/resources/stories/actions/listStoriesByProduct';
import type { Product, ProductQuantityPolicy } from '../api/types';
import { Button } from '../components/ui/Button';
import { BackInStockForm } from '../components/catalog/BackInStockForm';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { AdBanner } from '../components/ui/AdBanner';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price } from '../components/ui/Price';
import { ImageGallery } from '../components/shop/ImageGallery';
import { WeightSelector } from '../components/shop/WeightSelector';
import { ImageActions } from '../components/ui/ImageActions';
import { Seo } from '../components/ui/Seo';
import { StoryRail } from '../components/story/StoryRail';
import { RecentlyViewed } from '../components/product/RecentlyViewed';
import { PlacedContent } from '../components/content/PlacedContent';
import { useAuth } from '../auth/AuthProvider';
import { useAsync } from '../hooks/useAsync';
import { rememberProduct } from '../hooks/useRecentlyViewed';
import { Icon } from '../icons/Icon';
import { useCart } from '../state/CartProvider';
import { useCompare } from '../state/CompareProvider';
import { useWishlist } from '../state/WishlistProvider';
import { formatQuantity, formatNumber, minimumOrderAmount } from '../lib/quantity';
import { breadcrumbSchema, faqSchema, productSchema } from '../lib/schema';
import { absoluteUrl, currencyTitle, mediaUrl } from '../lib/site';

const eachPolicy: ProductQuantityPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 99 };

/** Answers built only from the product record, so the FAQ can never contradict the page. */
function productFaq(product: Product): { question: string; answer: string }[] {
  const policy = product.quantityPolicy;
  const currency = currencyTitle(product.currency);
  const priceLine = policy?.byWeight
    ? `قیمت هر کیلوگرم ${formatNumber(product.price)} ${currency} است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.`
    : `قیمت هر ${product.unit} ${formatNumber(product.price)} ${currency} است.`;

  return [
    { question: `قیمت ${product.name} چقدر است؟`, answer: priceLine },
    {
      question: 'حداقل مقدار سفارش و گام افزایش چقدر است؟',
      answer: policy
        ? `حداقل سفارش ${formatQuantity(policy.minimumQuantity, policy, product.unit)} و هر بار افزایش ${formatQuantity(policy.step, policy, product.unit)} است.`
        : 'مقدار سفارش این کالا یک واحد است.'
    },
    {
      question: `آیا ${product.name} موجود است؟`,
      answer: product.available
        ? 'بله، این کالا در حال حاضر قابل سفارش است و موجودی هنگام ثبت سفارش بررسی می‌شود.'
        : 'این کالا در حال حاضر ناموجود است و تا شارژ انبار قابل سفارش نیست.'
    },
    {
      question: 'هزینهٔ ارسال چگونه محاسبه می‌شود؟',
      answer: 'پس از انتخاب نشانی در مرحلهٔ تسویه حساب، روش‌های ارسال مجاز برای منطقهٔ شما و هزینهٔ هر روش نمایش داده می‌شود.'
    }
  ];
}

export function ProductDetailsPage() {
  const { productId = '' } = useParams();
  const product = useAsync((signal) => getProduct(productId, signal), [productId]);
  const comments = useAsync((signal) => listComments(productId, signal), [productId]);
  const stories = useAsync((signal) => listStoriesByProduct(productId, signal), [productId]);
  const categories = useAsync((signal) => listCategories(signal), []);
  const { isAuthenticated } = useAuth();
  const cart = useCart();
  const wishlist = useWishlist();
  const compare = useCompare();

  const policy = product.data?.quantityPolicy ?? eachPolicy;
  const [quantity, setQuantity] = useState(policy.minimumQuantity);
  const [message, setMessage] = useState<string | null>(null);
  const [commentText, setCommentText] = useState('');
  const [commentError, setCommentError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [adding, setAdding] = useState(false);

  // A weighted product starts at its minimum quantity (for example 250 grams), not at 1.
  useEffect(() => {
    if (product.data) setQuantity(product.data.quantityPolicy?.minimumQuantity ?? 1);
  }, [product.data]);

  // Local-only memory for the "recently viewed" rail; no request is sent for it.
  useEffect(() => {
    if (product.data) rememberProduct(product.data);
  }, [product.data]);

  const jsonLd = useMemo(() => {
    if (!product.data) return null;
    const data = product.data;
    const path = `/products/${encodeURIComponent(data.id)}`;
    const categoryName = categories.data?.find((category) => category.id === data.categoryId)?.name ?? null;
    const crumbs = [
      { name: 'خانه', path: '/' },
      { name: 'فروشگاه', path: '/search' },
      ...(categoryName ? [{ name: categoryName, path: `/categories/${encodeURIComponent(data.categoryId)}` }] : []),
      { name: data.name, path }
    ];

    return [
      productSchema(data, { path, categoryName }),
      breadcrumbSchema(crumbs),
      faqSchema(productFaq(data)),
      {
        '@context': 'https://schema.org',
        '@type': 'WebPage',
        url: absoluteUrl(path),
        inLanguage: 'fa-IR',
        speakable: { '@type': 'SpeakableSpecification', cssSelector: ['.answer-summary', '.fact-list'] }
      }
    ];
  }, [product.data, categories.data]);

  if (product.loading) return <PageSkeleton rows={4} />;
  if (product.error) return <ErrorState message={product.error} onRetry={product.reload} />;
  if (!product.data) return null;

  const data = product.data;
  const pricePerKilogram = data.pricePerKilogram ?? null;
  // D1: the headline is the charge for the minimum order; the per-kilogram line stays secondary.
  const minimumAmount = minimumOrderAmount(data.price, policy);
  const minimumOriginal =
    data.originalPrice === null || data.originalPrice === undefined
      ? null
      : minimumOrderAmount(data.originalPrice, policy);
  const categoryName = categories.data?.find((category) => category.id === data.categoryId)?.name ?? null;
  const faq = productFaq(data);
  const crumbs = [
    { name: 'خانه', path: '/' },
    { name: 'فروشگاه', path: '/search' },
    ...(categoryName ? [{ name: categoryName, path: `/categories/${encodeURIComponent(data.categoryId)}` }] : []),
    { name: data.name, path: `/products/${encodeURIComponent(data.id)}` }
  ];

  async function handleAdd() {
    setMessage(null);
    setAdding(true);
    try {
      const ok = await cart.add(data, quantity);
      if (ok) setMessage(`${formatQuantity(quantity, policy, data.unit)} به سبد خرید اضافه شد.`);
    } finally {
      setAdding(false);
    }
  }

  async function handleComment() {
    if (!commentText.trim()) return;
    setSubmitting(true);
    setCommentError(null);
    try {
      await addComment(data.id, commentText.trim());
      setCommentText('');
      comments.reload();
    } catch (failure) {
      setCommentError(errorMessage(failure));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <>
      <Seo
        title={`خرید ${data.name} | قیمت و مشخصات`}
        description={data.description}
        image={mediaUrl(data.imageUrl) || null}
        type="product"
        jsonLd={jsonLd}
        canonicalPath={`/products/${encodeURIComponent(data.id)}`}
        keywords={[data.name, categoryName ?? 'خواربار', 'خرید آنلاین']}
      />
      <Breadcrumbs items={crumbs} />

      <div className="product-detail">
        <div className="product-detail-media relative">
          <ImageGallery images={data.images} fallbackUrl={data.imageUrl} alt={data.name} />
          {/* skill: image-actions - save and compare stay over the picture, 48px each. */}
          <div className="absolute end-3 top-3">
            <ImageActions productId={data.id} productName={data.name} />
          </div>
        </div>
        <div className="product-detail-info">
          <p className="eyebrow">خوبی‌های هر روز</p>
          <h1>{data.name}</h1>
          <p className="answer-summary">{data.description}</p>
          <p className="muted">{data.unit} · {data.available ? 'موجود' : 'ناموجود'}</p>
          <Price amount={minimumAmount} original={minimumOriginal} currency={data.currency} />
          {policy.byWeight && pricePerKilogram ? (
            <p className="muted">قیمت هر کیلوگرم: {formatNumber(pricePerKilogram)} {data.currency === 'TOM' ? 'تومان' : data.currency}</p>
          ) : null}

          {/* skill: input-fields - WeightSelector stores one base quantity; cart.add still receives grams. */}
          <WeightSelector
            value={quantity}
            onChange={setQuantity}
            policy={policy}
            unitPrice={data.price}
            currency={data.currency}
            unitTitle={data.unit}
            busy={cart.busy}
            label="مقدار سفارش"
          />

          <div className="product-detail-actions">
            <Button
              icon={<Icon name="Cart" size={20} />}
              disabled={!data.available || cart.busy}
              loading={adding}
              onClick={handleAdd}
            >
              افزودن {formatQuantity(quantity, policy, data.unit)} به سبد خرید
            </Button>
            <Button
              variant="secondary"
              className={wishlist.has(data.id) ? 'is-active' : ''}
              onClick={() => void wishlist.toggle(data.id).catch((failure: unknown) => setMessage(errorMessage(failure)))}
            >
              {wishlist.has(data.id) ? 'ذخیره شده' : 'ذخیره محصول'}
            </Button>
            <Button variant="secondary" onClick={() => compare.toggle(data.id)}>
              {compare.has(data.id) ? 'در مقایسه' : 'افزودن به مقایسه'}
            </Button>
          </div>
          {message ? <p className="inline-note" role="status">{message}</p> : null}
          {cart.error ? <p className="inline-error" role="alert">{cart.error}</p> : null}
          {!data.available ? <BackInStockForm productId={data.id} /> : null}

          <dl className="fact-list">
            <div>
              <dt>واحد فروش</dt>
              <dd>{policy.byWeight ? 'وزنی (گرم و کیلوگرم)' : data.unit}</dd>
            </div>
            <div>
              <dt>حداقل سفارش</dt>
              <dd>{formatQuantity(policy.minimumQuantity, policy, data.unit)}</dd>
            </div>
            <div>
              <dt>گام افزایش</dt>
              <dd>{formatQuantity(policy.step, policy, data.unit)}</dd>
            </div>
            <div>
              <dt>وضعیت</dt>
              <dd>{data.available ? 'موجود برای سفارش' : 'ناموجود'}</dd>
            </div>
          </dl>
        </div>
      </div>

      {/* skill: sales-scenario-layouts - one sticky action on a phone, above the floating bar. */}
      {/* D6: the bar follows the bottom nav instead of a hard-coded offset, so no dead band appears. */}
      <div
        className="glass-dense fixed inset-x-3 z-40 flex items-center gap-3 rounded-card p-3 md:hidden"
        style={{ bottom: 'calc(var(--bottom-nav-space, 0px) + 12px)' }}
      >
        <div className="grid">
          <span className="text-xs text-muted">قیمت</span>
          <Price amount={minimumAmount} currency={data.currency} />
        </div>
        <Button
          block
          className="ms-auto"
          disabled={!data.available || cart.busy}
          loading={adding}
          onClick={handleAdd}
        >
          {data.available ? `افزودن ${formatQuantity(quantity, policy, data.unit)}` : 'اطلاع از موجودی'}
        </Button>
      </div>

      <AdBanner placement={2} productId={data.id} />

      {/* A recipe that uses this product is the fastest way into a full basket. */}
      <StoryRail stories={stories.data ?? []} title="دستور پخت با این محصول" />

      <PlacedContent placement="Product" productId={data.id} title="راهنمای نگهداری و مصرف" />

      <section className="section" aria-labelledby="product-faq">
        <h2 id="product-faq">پرسش‌های رایج دربارهٔ {data.name}</h2>
        <ul className="faq-list">
          {faq.map((item) => (
            <li key={item.question}>
              <details>
                <summary>{item.question}</summary>
                <p>{item.answer}</p>
              </details>
            </li>
          ))}
        </ul>
      </section>

      <section className="section">
        <h2>نظر خریداران</h2>
        {comments.loading ? <PageSkeleton rows={2} /> : null}
        {comments.data && comments.data.length === 0 ? <p className="muted">هنوز نظری ثبت نشده است.</p> : null}
        <ul className="comment-list">
          {(comments.data ?? []).map((comment) => (
            <li key={comment.id} className="comment">
              <strong>{comment.displayName}</strong>
              <p>{comment.text}</p>
            </li>
          ))}
        </ul>

        {isAuthenticated ? (
          <div className="comment-form">
            <label htmlFor="comment">نظر شما</label>
            <textarea id="comment" rows={3} value={commentText} onChange={(event) => setCommentText(event.target.value)} />
            {commentError ? <p className="inline-error" role="alert">{commentError}</p> : null}
            <Button
              loading={submitting}
              disabled={!commentText.trim()}
              onClick={handleComment}
            >
              {submitting ? 'در حال ارسال…' : 'ثبت نظر'}
            </Button>
          </div>
        ) : (
          <p className="muted">
            برای ثبت نظر <Link className="text-link" to="/login">وارد حساب خود شوید</Link>.
          </p>
        )}
      </section>

      <RecentlyViewed excludeId={data.id} />
    </>
  );
}
