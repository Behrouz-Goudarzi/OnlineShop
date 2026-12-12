import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { listComments } from '../api/resources/comments/actions/listComments';
import { getProduct } from '../api/resources/catalog/actions/getProduct';
import { resolveProductSlug } from '../api/resources/catalog/actions/resolveProductSlug';
import { listCategories } from '../api/resources/catalog/actions/listCategories';
import { listStoriesByProduct } from '../api/resources/stories/actions/listStoriesByProduct';
import type { Product, ProductQuantityPolicy } from '../api/types';
import type { ProductComment } from '../api/types';
import { Button } from '../components/ui/Button';
import { BackInStockForm } from '../components/catalog/BackInStockForm';
import { ProductCommentForm } from '../components/catalog/ProductCommentForm';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { AdBanner } from '../components/ui/AdBanner';
import { ErrorState } from '../components/ui/ErrorState';
import { PageSkeleton } from '../components/ui/PageSkeleton';
import { Price } from '../components/ui/Price';
import { ImageGallery } from '../components/shop/ImageGallery';
import { WeightSelector } from '../components/shop/WeightSelector';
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
import { formatQuantity, formatNumber, isLowStock } from '../lib/quantity';
import { productDetailPath } from '../lib/productUrl';
import { categoryPath } from '../lib/publicPaths';
import { breadcrumbSchema, faqSchema, productSchema } from '../lib/schema';
import { absoluteUrl, currencyTitle, mediaUrl } from '../lib/site';

const eachPolicy: ProductQuantityPolicy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 99 };
const commentsPageSize = 20;

/** Answers built only from the product record, so the FAQ can never contradict the page. */
function productFaq(product: Product): { question: string; answer: string }[] {
  const policy = product.quantityPolicy;
  const currency = currencyTitle(product.currency);
  const unitPrice = policy?.byWeight ? product.pricePerKilogram ?? product.price : product.pricePerUnit ?? product.price;
  const priceLine = policy?.byWeight
    ? `قیمت هر کیلوگرم ${formatNumber(unitPrice)} ${currency} است و مبلغ نهایی بر اساس وزن انتخابی محاسبه می‌شود.`
    : `قیمت هر ${product.unit} ${formatNumber(unitPrice)} ${currency} است.`;
  const tierLine = policy?.discountTiers?.length
    ? `تخفیف به‌صورت خودکار روی مبلغ همان مقدار اعمال می‌شود: ${[...policy.discountTiers].sort((a, b) => a.minimumQuantity - b.minimumQuantity).map((tier) => `از ${formatQuantity(tier.minimumQuantity, policy, product.unit)} ${tier.percent.toLocaleString('fa-IR')}٪`).join('، ')}.`
    : 'برای این کالا تخفیف پلکانی تعریف نشده است.';

  return [
    { question: `قیمت ${product.name} چقدر است؟`, answer: priceLine },
    { question: 'تخفیف پلکانی چگونه محاسبه می‌شود؟', answer: tierLine },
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
  const { productId: productPath = '' } = useParams();
  const navigate = useNavigate();
  const product = useAsync(async (signal) => {
    const id = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(productPath)
      ? productPath
      : (await resolveProductSlug(productPath, signal)).product.productId;
    return { requestedPath: productPath, product: await getProduct(id, signal) };
  }, [productPath]);
  const currentProduct = product.data?.requestedPath === productPath
    ? product.data.product
    : null;
  const productId = currentProduct?.id ?? '';
  const comments = useAsync((signal) => productId ? listComments(productId, signal) : Promise.resolve([]), [productId]);
  const stories = useAsync((signal) => productId ? listStoriesByProduct(productId, signal) : Promise.resolve([]), [productId]);
  const categories = useAsync((signal) => listCategories(signal), []);
  const { isAuthenticated } = useAuth();
  const cart = useCart();
  const wishlist = useWishlist();
  const compare = useCompare();

  const policy = currentProduct?.quantityPolicy ?? eachPolicy;
  const [quantity, setQuantity] = useState(policy.minimumQuantity);
  const [message, setMessage] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [savingWishlist, setSavingWishlist] = useState(false);
  const [activeDetailsTab, setActiveDetailsTab] = useState<'description' | 'specs' | 'reviews'>('description');
  const [additionalComments, setAdditionalComments] = useState<ProductComment[]>([]);
  const [loadingMoreComments, setLoadingMoreComments] = useState(false);
  const [moreCommentsError, setMoreCommentsError] = useState<string | null>(null);
  const [hasMoreComments, setHasMoreComments] = useState(true);
  const [mainActionVisible, setMainActionVisible] = useState(true);
  const feedbackTimer = useRef<number | null>(null);
  const mainActionRef = useRef<HTMLDivElement | null>(null);
  const commentsRequestRef = useRef(0);

  useEffect(() => {
    commentsRequestRef.current += 1;
    setAdditionalComments([]);
    setLoadingMoreComments(false);
    setMoreCommentsError(null);
    setHasMoreComments(true);
  }, [productId]);

  useEffect(() => {
    if (!currentProduct?.slug || currentProduct.slug === productPath) return;
    navigate(productDetailPath(currentProduct), { replace: true });
  }, [currentProduct?.id, currentProduct?.slug, productPath, navigate]);

  const loadMoreComments = async () => {
    if (!comments.data || loadingMoreComments || !hasMoreComments) return;
    const requestGeneration = commentsRequestRef.current;
    setLoadingMoreComments(true);
    setMoreCommentsError(null);
    try {
      const nextPage = await listComments(productId, undefined,
        comments.data.length + additionalComments.length, commentsPageSize);
      if (commentsRequestRef.current !== requestGeneration) return;
      setAdditionalComments((current) => {
        const knownIds = new Set([...comments.data!, ...current].map((comment) => comment.id));
        return [...current, ...nextPage.filter((comment) => !knownIds.has(comment.id))];
      });
      setHasMoreComments(nextPage.length === commentsPageSize);
    } catch (failure) {
      if (commentsRequestRef.current === requestGeneration) setMoreCommentsError(errorMessage(failure));
    } finally {
      if (commentsRequestRef.current === requestGeneration) setLoadingMoreComments(false);
    }
  };

  const reloadComments = () => {
    commentsRequestRef.current += 1;
    setAdditionalComments([]);
    setHasMoreComments(true);
    setMoreCommentsError(null);
    comments.reload();
  };

  // A weighted product starts at its minimum quantity (for example 250 grams), not at 1.
  useEffect(() => {
    if (currentProduct) setQuantity(currentProduct.quantityPolicy?.minimumQuantity ?? 1);
  }, [currentProduct]);

  useEffect(() => () => {
    if (feedbackTimer.current !== null) window.clearTimeout(feedbackTimer.current);
  }, []);

  // Local-only memory for the "recently viewed" rail; no request is sent for it.
  useEffect(() => {
    if (currentProduct) rememberProduct(currentProduct);
  }, [currentProduct]);

  useEffect(() => {
    const target = mainActionRef.current;
    if (!target || typeof IntersectionObserver === 'undefined') return;
    const observer = new IntersectionObserver(([entry]) => setMainActionVisible(Boolean(entry?.isIntersecting)), { threshold: 0.15 });
    observer.observe(target);
    return () => observer.disconnect();
  }, [currentProduct]);

  const jsonLd = useMemo(() => {
    if (!currentProduct) return null;
    const data = currentProduct;
    const path = productDetailPath(data);
    const productCategory = categories.data?.find((category) => category.id === data.categoryId);
    const categoryName = productCategory?.name ?? null;
    const crumbs = [
      { name: 'خانه', path: '/' },
      { name: 'فروشگاه', path: '/search' },
      ...(productCategory ? [{ name: productCategory.name, path: categoryPath(productCategory) }] : []),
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
  }, [currentProduct, categories.data]);

  if (product.loading) return <PageSkeleton rows={4} />;
  if (product.error) return <ErrorState message={product.error} onRetry={product.reload} />;
  if (!currentProduct) return null;

  const data = currentProduct;
  const cartLine = cart.cart.items.find((line) => line.product.id === data.id);
  const inCartQuantity = cartLine?.quantity ?? 0;
  const availableToAdd = typeof data.stockQuantity === 'number'
    ? Math.max(0, Math.floor(data.stockQuantity) - inCartQuantity)
    : Math.max(0, policy.maximumQuantity - inCartQuantity);
  const selectedPolicy: ProductQuantityPolicy = {
    ...policy,
    maximumQuantity: Math.max(
      policy.minimumQuantity,
      Math.min(policy.maximumQuantity, availableToAdd),
    ),
  };
  const stockBelowMinimum = availableToAdd < policy.minimumQuantity;
  const canOrder = data.available && !stockBelowMinimum;
  const unitPrice = policy.byWeight ? data.pricePerKilogram ?? data.price : data.pricePerUnit ?? data.price;
  const activeTier = [...(policy.discountTiers ?? [])]
    .sort((a, b) => b.minimumQuantity - a.minimumQuantity)
    .find((tier) => quantity >= tier.minimumQuantity);
  // D1: show the selected quantity total, after its eligible product quantity discount.
  const selectedBaseAmount = policy.byWeight ? (unitPrice * quantity) / 1000 : unitPrice * quantity;
  const selectedAmount = Math.round(selectedBaseAmount * (1 - (activeTier?.percent ?? 0) / 100));
  const selectedOriginal =
    data.originalPrice === null || data.originalPrice === undefined
      ? null
      : Math.round(policy.byWeight ? (data.originalPrice * quantity) / 1000 : data.originalPrice * quantity);
  const productCategory = categories.data?.find((category) => category.id === data.categoryId);
  const categoryName = productCategory?.name ?? null;
  const faq = productFaq(data);
  const crumbs = [
    { name: 'خانه', path: '/' },
    { name: 'فروشگاه', path: '/search' },
    ...(productCategory ? [{ name: productCategory.name, path: categoryPath(productCategory) }] : []),
    { name: data.name, path: productDetailPath(data) }
  ];

  async function handleAdd() {
    if (!canOrder || quantity > availableToAdd) return;
    setMessage(null);
    setAdding(true);
    try {
      const result = await cart.add(data, quantity);
      if (result) showFeedback(result === 'queued'
        ? `${formatQuantity(quantity, policy, data.unit)} پس از اتصال به سبد افزوده می‌شود.`
        : `${formatQuantity(quantity, policy, data.unit)} به سبد خرید اضافه شد.`);
    } finally {
      setAdding(false);
    }
  }

  function showFeedback(text: string) {
    setMessage(text);
    if (feedbackTimer.current !== null) window.clearTimeout(feedbackTimer.current);
    feedbackTimer.current = window.setTimeout(() => setMessage(null), 3000);
  }

  async function handleRemoveFromCart() {
    if (!cartLine || cart.busy) return;
    const removed = await cart.remove(cartLine.id);
    if (removed) showFeedback('این کالا از سبد خرید حذف شد.');
  }

  async function handleWishlist() {
    if (savingWishlist) return;
    const wasSaved = wishlist.has(data.id);
    setSavingWishlist(true);
    try {
      await wishlist.toggle(data.id);
      showFeedback(wasSaved ? `${data.name} از ذخیره‌ها حذف شد.` : `${data.name} ذخیره شد.`);
    } catch (failure) {
      showFeedback(errorMessage(failure));
    } finally {
      setSavingWishlist(false);
    }
  }

  async function handleShare() {
    const url = window.location.href;
    try {
      if (navigator.share) {
        await navigator.share({ title: data.name, text: data.description, url });
        return;
      }
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(url);
        showFeedback('پیوند محصول کپی شد.');
        return;
      }
      showFeedback(`پیوند محصول: ${url}`);
    } catch (failure) {
      if (failure instanceof DOMException && failure.name === 'AbortError') return;
      showFeedback('اشتراک‌گذاری در این مرورگر در دسترس نیست.');
    }
  }

  function handleDetailsTabKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    const tabs = ['description', 'specs', 'reviews'] as const;
    const current = tabs.indexOf(activeDetailsTab);
    const rtl = getComputedStyle(event.currentTarget).direction === 'rtl';
    const delta = event.key === 'ArrowRight' ? (rtl ? -1 : 1) : event.key === 'ArrowLeft' ? (rtl ? 1 : -1) : 0;
    const next = event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : (current + delta + tabs.length) % tabs.length;
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft' && event.key !== 'Home' && event.key !== 'End') return;
    event.preventDefault();
    const tab = tabs[next];
    if (!tab) return;
    setActiveDetailsTab(tab);
    event.currentTarget.querySelector<HTMLButtonElement>(`[data-product-tab="${tab}"]`)?.focus();
  }

  return (
    <>
      <Seo
        title={`خرید ${data.name} | قیمت و مشخصات`}
        description={data.description}
        image={mediaUrl(data.imageUrl) || null}
        type="product"
        jsonLd={jsonLd}
        canonicalPath={productDetailPath(data)}
        keywords={[data.name, categoryName ?? 'خواربار', 'خرید آنلاین']}
      />
      <Breadcrumbs items={crumbs} />

      <div className="product-detail">
        <div className="product-detail-media relative">
          <ImageGallery images={data.images} fallbackUrl={data.imageUrl} alt={data.name} />
        </div>
        <div className="product-detail-info glass">
          <p className="eyebrow">{categoryName || 'خوبی‌های هر روز'}</p>
          <h1>{data.name}</h1>
          <p className="answer-summary">{data.description}</p>
          <p className="muted">{data.unit} · {canOrder ? 'موجود' : 'ناموجود'}</p>
          <div className="product-unit-price">
            <span className="muted">قیمت {policy.byWeight ? 'هر کیلوگرم' : `هر ${data.unit || 'عدد'}`}</span>
            <Price amount={unitPrice} original={data.originalPrice} currency={data.currency} />
          </div>
          <div className="product-package-policy">
            <span>{policy.byWeight ? 'وزن بسته' : 'مقدار هر واحد'}</span>
            <strong>{formatQuantity(policy.minimumQuantity, policy, data.unit)}</strong>
            {policy.step !== policy.minimumQuantity ? <small>افزایش هر مرحله: {formatQuantity(policy.step, policy, data.unit)}</small> : null}
          </div>
          {policy.discountTiers?.length ? <div className="product-discount-policy" aria-label="شرایط تخفیف پلکانی">
            <strong>تخفیف پلکانی خودکار</strong>
            <div>{[...policy.discountTiers].sort((a, b) => a.minimumQuantity - b.minimumQuantity).map((tier) => <span key={`${tier.minimumQuantity}-${tier.percent}`} className={quantity >= tier.minimumQuantity ? 'is-active' : ''}>
              از {formatQuantity(tier.minimumQuantity, policy, data.unit)} <b>{tier.percent.toLocaleString('fa-IR')}٪</b>
            </span>)}</div>
          </div> : null}

          {/* skill: input-fields - WeightSelector stores one base quantity; cart.add still receives grams. */}
          <WeightSelector
            value={quantity}
            onChange={setQuantity}
            policy={selectedPolicy}
            unitPrice={unitPrice}
            currency={data.currency}
            unitTitle={data.unit}
            busy={cart.busy}
            label="مقدار سفارش"
          />

          {canOrder && isLowStock(data.stockQuantity, policy.minimumQuantity) && (
            <p className="inline-note">موجودی محدود؛ فقط {formatQuantity(data.stockQuantity, policy, data.unit)} باقی مانده.</p>
          )}
          <div className="product-detail-actions">
            <div className="product-main-action" ref={mainActionRef}>
            <Button
              block
              variant="glass"
              icon={<Icon name="Cart" size={20} />}
              disabled={!canOrder || cart.busy || quantity > availableToAdd}
              loading={adding}
              onClick={handleAdd}
            >
              {inCartQuantity > 0 ? 'افزودن بیشتر' : 'افزودن به سبد'}
            </Button>
            </div>
            <button
              type="button"
              className="icon-button neu-btn"
              aria-label={wishlist.has(data.id) ? `حذف ${data.name} از ذخیره‌ها` : `ذخیره ${data.name}`}
              aria-pressed={wishlist.has(data.id)}
              aria-busy={savingWishlist || undefined}
              title={wishlist.has(data.id) ? 'حذف از ذخیره‌ها' : 'ذخیره محصول'}
              disabled={savingWishlist}
              onClick={() => void handleWishlist()}
            >
              <Icon name="Save" size={20} />
            </button>
            <button
              type="button"
              className="icon-button neu-btn"
              aria-label={compare.has(data.id) ? `حذف ${data.name} از مقایسه` : `افزودن ${data.name} به مقایسه`}
              aria-pressed={compare.has(data.id)}
              title={compare.has(data.id) ? 'حذف از مقایسه' : 'افزودن به مقایسه'}
              onClick={() => compare.toggle(data.id)}
            >
              <Icon name="Compare" size={20} />
            </button>
            <button
              type="button"
              className="icon-button neu-btn"
              aria-label={`اشتراک‌گذاری ${data.name}`}
              title="اشتراک‌گذاری محصول"
              onClick={() => void handleShare()}
            >
              <Icon name="Share" size={20} />
            </button>
          </div>
          {inCartQuantity > 0 ? <div className="product-in-cart" role="status">
            <span className="product-in-cart-label"><Icon name="Cart" size={16} /><span>در سبد خرید شما</span></span>
            <strong className="product-in-cart-quantity">{formatQuantity(inCartQuantity, policy, data.unit)}</strong>
            <button type="button" className="product-remove-cart" onClick={() => void handleRemoveFromCart()} disabled={cart.busy} aria-label={`حذف ${data.name} از سبد`}>
              <Icon name="Remove" size={16} /><span>حذف کالا</span>
            </button>
          </div> : null}
          <p className="product-purchase-help">ارسال و هزینه پس از انتخاب نشانی مشخص می‌شود؛ شرایط بازگشت را در پرسش‌های رایج ببینید.</p>
          <p className={`glass-dense inline-note product-inline-toast${message ? '' : ' is-empty'}`} role="status" aria-live="polite" aria-hidden={!message}>{message || '\u00a0'}</p>
          {cart.error ? <p className="inline-error" role="alert">{cart.error}</p> : null}
          {!canOrder ? <BackInStockForm key={data.id} productId={data.id} /> : null}
        </div>
      </div>

      {/* skill: sales-scenario-layouts - one sticky action on a phone, above the floating bar. */}
      {/* D6: the bar follows the bottom nav instead of a hard-coded offset, so no dead band appears. */}
      <div
        className={`product-sticky-purchase glass-dense fixed inset-x-3 z-40 flex items-center gap-3 rounded-card p-3 md:hidden${mainActionVisible ? ' is-hidden' : ''}`}
        aria-hidden={mainActionVisible}
        inert={mainActionVisible}
        style={{ bottom: 'calc(var(--bottom-nav-space, 0px) + 16px)' }}
      >
        <div className="product-sticky-price">
          <Price amount={selectedAmount} original={selectedOriginal} currency={data.currency} />
          <span>{canOrder ? formatQuantity(quantity, policy, data.unit) : 'ناموجود'}</span>
        </div>
        <Button
          variant="glass"
          className="product-sticky-add"
          icon={<Icon name="Cart" size={20} />}
          aria-label="افزودن به سبد خرید"
          disabled={!canOrder || cart.busy || quantity > availableToAdd}
          loading={adding}
          onClick={handleAdd}
        />
      </div>

      <AdBanner placement={2} productId={data.id} />

      {/* A recipe that uses this product is the fastest way into a full basket. */}
      <StoryRail stories={stories.data ?? []} title="دستور پخت با این محصول" />

      <PlacedContent placement="Product" productId={data.id} title="راهنمای نگهداری و مصرف" />

      <section className="product-details-tabs-section" aria-label={`جزئیات ${data.name}`}>
        <div className="product-tabs glass" role="tablist" aria-label="بخش‌های جزئیات محصول" onKeyDown={handleDetailsTabKeyDown}>
          {([
            ['description', 'توضیحات'],
            ['specs', 'مشخصات'],
            ['reviews', 'نظر خریداران'],
          ] as const).map(([tab, label]) => (
            <button
              key={tab}
              type="button"
              role="tab"
              data-product-tab={tab}
              id={`product-tab-${tab}`}
              aria-selected={activeDetailsTab === tab}
              aria-controls={`product-panel-${tab}`}
              tabIndex={activeDetailsTab === tab ? 0 : -1}
              className={activeDetailsTab === tab ? 'active' : ''}
              onClick={() => setActiveDetailsTab(tab)}
            >
              {label}
            </button>
          ))}
        </div>

        <section id="product-panel-description" role="tabpanel" aria-labelledby="product-tab-description" tabIndex={0} hidden={activeDetailsTab !== 'description'} className="product-tab-panel glass">
          <h2>توضیحات {data.name}</h2>
          <p>{data.description}</p>
          <h3 id="product-faq">پرسش‌های رایج</h3>
          <ul className="faq-list">
            {faq.map((item) => (
              <li key={item.question}><details><summary>{item.question}</summary><p>{item.answer}</p></details></li>
            ))}
          </ul>
        </section>

        <section id="product-panel-specs" role="tabpanel" aria-labelledby="product-tab-specs" tabIndex={0} hidden={activeDetailsTab !== 'specs'} className="product-tab-panel glass">
          <h2>مشخصات {data.name}</h2>
          <dl className="fact-list">
            <div><dt>واحد فروش</dt><dd>{policy.byWeight ? 'وزنی (گرم و کیلوگرم)' : data.unit}</dd></div>
            <div><dt>حداقل سفارش</dt><dd>{formatQuantity(policy.minimumQuantity, policy, data.unit)}</dd></div>
            <div><dt>گام افزایش</dt><dd>{formatQuantity(policy.step, policy, data.unit)}</dd></div>
            <div><dt>وضعیت</dt><dd>{canOrder ? 'موجود برای سفارش' : 'ناموجود'}</dd></div>
          </dl>
        </section>

        <section id="product-panel-reviews" role="tabpanel" aria-labelledby="product-tab-reviews" tabIndex={0} hidden={activeDetailsTab !== 'reviews'} className="product-tab-panel glass">
          <h2>نظر خریداران</h2>
          {comments.loading ? <PageSkeleton rows={2} /> : null}
          {comments.error ? <ErrorState message={comments.error} onRetry={reloadComments} /> : null}
          {comments.data && comments.data.length === 0 && additionalComments.length === 0 ? <p className="muted">هنوز نظری ثبت نشده است.</p> : null}
          <ul className="comment-list">
            {[...(comments.data ?? []), ...additionalComments].map((comment) => (
              <li key={comment.id} className="comment"><strong>{comment.displayName}</strong><p>{comment.text}</p></li>
            ))}
          </ul>
          {moreCommentsError ? <p className="inline-error" role="alert">{moreCommentsError}</p> : null}
          {comments.data && hasMoreComments ? <Button variant="glass" disabled={loadingMoreComments} loading={loadingMoreComments}
            onClick={() => void loadMoreComments()}>{moreCommentsError ? 'تلاش دوباره برای دیدن نظرها' : 'نظرهای بیشتر'}</Button> : null}
          {isAuthenticated ? (
            <ProductCommentForm key={data.id} productId={data.id} onSubmitted={reloadComments} />
          ) : (
            <p className="muted">برای ثبت نظر <Link className="text-link" to="/login">وارد حساب خود شوید</Link>.</p>
          )}
        </section>
      </section>

      <RecentlyViewed excludeId={data.id} />
    </>
  );
}
