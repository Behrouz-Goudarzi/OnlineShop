import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  Archive,
  ArrowRight,
  ImagePlus,
  LoaderCircle,
  Plus,
  Save,
  Send,
  Star,
  Trash2
} from 'lucide-react';
import { getProduct } from '../../api/resources/catalog/actions/getProduct';
import { createProduct } from '../../api/resources/catalog/actions/createProduct';
import { updateProductAdmin } from '../../api/resources/catalog/actions/updateProductAdmin';
import { updateProductDetails } from '../../api/resources/catalog/actions/updateProductDetails';
import { changeProductPrice } from '../../api/resources/catalog/actions/changeProductPrice';
import { changeWeightQuantityPolicy } from '../../api/resources/catalog/actions/changeWeightQuantityPolicy';
import { changeProductCategory } from '../../api/resources/catalog/actions/changeProductCategory';
import { changeDiscountTiers } from '../../api/resources/catalog/actions/changeDiscountTiers';
import { replaceProductTags } from '../../api/resources/catalog/actions/replaceProductTags';
import { addRelatedProduct } from '../../api/resources/catalog/actions/addRelatedProduct';
import { removeRelatedProduct } from '../../api/resources/catalog/actions/removeRelatedProduct';
import { addBundleItem } from '../../api/resources/catalog/actions/addBundleItem';
import { addDiscountPolicy } from '../../api/resources/catalog/actions/addDiscountPolicy';
import { removeDiscountPolicy } from '../../api/resources/catalog/actions/removeDiscountPolicy';
import { addProductImage } from '../../api/resources/catalog/actions/addProductImage';
import { setDefaultProductImage } from '../../api/resources/catalog/actions/setDefaultProductImage';
import { removeProductImage } from '../../api/resources/catalog/actions/removeProductImage';
import { publishProduct } from '../../api/resources/catalog/actions/publishProduct';
import { archiveProduct } from '../../api/resources/catalog/actions/archiveProduct';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type {
  CatalogCategory,
  CatalogProduct,
  CatalogProductListItem,
  ProductDiscountTier
} from '../../api/resources/catalog/types';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { ConfirmDialog } from '../../components/ds/ConfirmDialog';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDate, formatMoney, formatNumber } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import { isHttpUrl, isRequired } from '../../lib/validation';
import styles from './ProductEditorPage.module.css';

type Tab = 'details' | 'price' | 'images' | 'relations' | 'discounts';
type ValidationIssue = { tab: Tab; fieldId: string; label: string; message: string };

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];

const units = [
  { value: 'Gram', title: 'گرمی' },
  { value: 'Piece', title: 'عددی' },
  { value: 'Package', title: 'بسته‌ای' },
  { value: 'Bundle', title: 'مجموعه' }
];

const relatedKinds = [
  { value: 'Similar', title: 'مشابه' },
  { value: 'Complementary', title: 'تکمیل‌کننده' },
  { value: 'CrossSell', title: 'فروش مکمل' },
  { value: 'UpSell', title: 'ارتقا' }
];

const policyKinds = [
  { value: 'General', title: 'تخفیف عمومی' },
  { value: 'Campaign', title: 'تخفیف کمپینی' },
  { value: 'Seasonal', title: 'تخفیف مناسبتی' }
];

interface EditorForm {
  name: string;
  description: string;
  categoryId: string;
  price: number;
  minimumQuantity: number;
  quantityIncrement: number;
  salesUnit: string;
  imageUrl: string;
  imageAlternativeText: string;
  /** D-06: food, perishable and hygiene goods come back only when defective, wrong or damaged. */
  nonReturnable: boolean;
}

const emptyForm: EditorForm = {
  name: '',
  description: '',
  categoryId: '',
  price: 0,
  minimumQuantity: 100,
  quantityIncrement: 100,
  salesUnit: 'Gram',
  imageUrl: '',
  imageAlternativeText: '',
  nonReturnable: false
};

function formFromProduct(product: CatalogProduct): EditorForm {
  return {
    name: product.name,
    description: product.description,
    categoryId: product.categoryId ?? '',
    price: product.price,
    minimumQuantity: product.minimumOrderQuantity,
    quantityIncrement: product.orderIncrement,
    salesUnit: product.salesUnit,
    imageUrl: product.defaultImageUrl || product.imageUrl || '',
    imageAlternativeText: product.images.find((image) => image.isDefault)?.alternativeText ?? '',
    nonReturnable: product.nonReturnable ?? false
  };
}

export function ProductEditorPage() {
  const { productId } = useParams();
  const isNew = !productId;
  const navigate = useNavigate();
  const { notify } = useToast();

  const [tab, setTab] = useState<Tab>('details');
  const [product, setProduct] = useState<CatalogProduct | null>(null);
  const [categories, setCategories] = useState<CatalogCategory[]>([]);
  const [allProducts, setAllProducts] = useState<CatalogProductListItem[]>([]);
  const [form, setForm] = useState<EditorForm>(emptyForm);
  const [tiers, setTiers] = useState<ProductDiscountTier[]>([]);
  const [tagsText, setTagsText] = useState('');
  const [loading, setLoading] = useState(!isNew);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [validationIssues, setValidationIssues] = useState<ValidationIssue[]>([]);
  const [focusFieldId, setFocusFieldId] = useState<string | null>(null);
  const [discardChangesOpen, setDiscardChangesOpen] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [actionBusy, setActionBusy] = useState<string | null>(null);

  const [imageAlt, setImageAlt] = useState('');
  const [imageDefault, setImageDefault] = useState(false);
  const [imageUrl, setImageUrl] = useState('');
  const [relationId, setRelationId] = useState('');
  const [relationKind, setRelationKind] = useState('Similar');
  const [bundleId, setBundleId] = useState('');
  const [bundleQuantity, setBundleQuantity] = useState('1');
  const [priceReason, setPriceReason] = useState('');
  const [policyName, setPolicyName] = useState('');
  const [policyKind, setPolicyKind] = useState('General');
  const [policyType, setPolicyType] = useState('Percentage');
  const [policyValue, setPolicyValue] = useState('10');
  const [policyStarts, setPolicyStarts] = useState(toLocalDateTime());
  const [policyEnds, setPolicyEnds] = useState('');
  const [policyEndError, setPolicyEndError] = useState<string | null>(null);
  const [policyMinimum, setPolicyMinimum] = useState('');
  const [policyPriority, setPolicyPriority] = useState('0');
  const [policyStackable, setPolicyStackable] = useState(false);

  const load = async (signal?: AbortSignal) => {
    const [categoryList, productResult, productPage] = await Promise.all([
      listCategories(signal),
      productId ? getProduct(productId, signal) : Promise.resolve(null),
      listProducts({ page: 1, pageSize: 100 }, signal)
    ]);
    setCategories(categoryList);
    setAllProducts(productPage.items);
    setProduct(productResult);
    if (productResult) {
      setForm(formFromProduct(productResult));
      setTiers(productResult.quantityDiscounts ?? []);
      setTagsText(productResult.tags.join('، '));
    }
  };

  useEffect(() => {
    const controller = new AbortController();
    setLoading(!isNew);
    setError(null);
    load(controller.signal)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error ? cause.message : 'بارگذاری محصول انجام نشد.');
      })
      .finally(() => setLoading(false));
    return () => controller.abort();
  }, [productId, isNew]);

  useEffect(() => {
    if (!focusFieldId) return;
    document.getElementById(focusFieldId)?.focus();
    setFocusFieldId(null);
  }, [focusFieldId, tab]);

  const refresh = async () => {
    if (!productId) return;
    await load();
    notify('اطلاعات محصول تازه شد.', 'success');
  };

  const save = async () => {
    setFormError(null);
    const issues: ValidationIssue[] = [];
    if (!isRequired(form.name)) issues.push({ tab: 'details', fieldId: 'product-name', label: 'نام محصول', message: 'نام محصول را وارد کنید.' });
    if (!isRequired(form.description)) issues.push({ tab: 'details', fieldId: 'product-description', label: 'توضیح', message: 'توضیح محصول را وارد کنید.' });
    if (!form.categoryId) issues.push({ tab: 'details', fieldId: 'product-category', label: 'دسته', message: 'دستهٔ محصول را انتخاب کنید.' });
    if (!(form.price > 0)) issues.push({ tab: 'price', fieldId: 'product-price', label: 'قیمت واحد', message: 'قیمت باید بزرگ‌تر از صفر باشد.' });
    if (form.minimumQuantity <= 0 || form.quantityIncrement <= 0) {
      const minimumInvalid = form.minimumQuantity <= 0;
      issues.push({ tab: 'price', fieldId: minimumInvalid ? 'product-min' : 'product-step', label: minimumInvalid ? 'حداقل تعداد' : 'گام تعداد', message: 'حداقل سفارش و گام تعداد باید مثبت باشند.' });
    }
    if (form.imageUrl && !isHttpUrl(form.imageUrl)) issues.push({ tab: 'images', fieldId: 'image-url', label: 'نشانی تصویر', message: 'نشانی تصویر باید با http یا https شروع شود.' });
    setValidationIssues(issues);
    if (issues.length > 0) return;

    setSaving(true);
    try {
      if (isNew) {
        const created = await createProduct({
          name: form.name.trim(),
          description: form.description.trim(),
          categoryId: form.categoryId,
          salesUnit: form.salesUnit,
          price: form.price,
          minimumQuantity: form.minimumQuantity,
          quantityIncrement: form.quantityIncrement,
          quantityDiscounts: tiers,
          imageUrl: form.imageUrl || null,
          imageAlternativeText: form.imageAlternativeText || null
        });
        notify('محصول ساخته شد.', 'success');
        navigate(`/catalog/${created.productId}`, { replace: true });
      } else {
        await updateProductAdmin(productId, {
          name: form.name.trim(),
          description: form.description.trim(),
          categoryId: form.categoryId || null,
          price: form.price,
          minimumQuantity: form.minimumQuantity,
          quantityIncrement: form.quantityIncrement,
          quantityDiscounts: tiers,
          nonReturnable: form.nonReturnable
        });
        notify('محصول ذخیره شد.', 'success');
        await refresh();
      }
    } catch (cause) {
      setFormError(cause instanceof Error ? cause.message : 'ذخیرهٔ محصول انجام نشد.');
    } finally {
      setSaving(false);
    }
  };

  const runDirect = async (label: string, action: () => Promise<unknown>) => {
    setActionBusy(label);
    setFormError(null);
    try {
      try {
        await action();
      } catch (cause) {
        setFormError(cause instanceof Error ? cause.message : `${label} انجام نشد.`);
        return;
      }
      notify(`${label} انجام شد.`, 'success');
      try {
        await refresh();
      } catch {
        setFormError(`عملیات ${label} انجام شد، اما بازخوانی اطلاعات محصول ناموفق بود.`);
      }
    } finally {
      setActionBusy(null);
    }
  };

  const uploadAndAttach = async (file: File | undefined) => {
    if (!file) return;
    if (!IMAGE_TYPES.includes(file.type)) { setFormError('فقط تصویر JPEG، PNG، WebP یا GIF قابل بارگذاری است.'); return; }
    if (file.size > MAX_IMAGE_BYTES) { setFormError('حجم تصویر نباید بیشتر از ۵ مگابایت باشد.'); return; }
    setUploading(true);
    setFormError(null);
    try {
      const uploaded = await uploadImage(file);
      if (isNew) {
        setForm((current) => ({ ...current, imageUrl: uploaded.url, imageAlternativeText: imageAlt || form.name }));
        notify('تصویر بارگذاری شد؛ با ذخیرهٔ محصول ثبت می‌شود.', 'success');
      } else if (productId) {
        await addProductImage(productId, uploaded.url, imageAlt || form.name, imageDefault);
        notify('تصویر به گالری اضافه شد.', 'success');
        await refresh();
      }
    } catch (cause) {
      setFormError(cause instanceof Error ? cause.message : 'بارگذاری تصویر انجام نشد.');
    } finally {
      setUploading(false);
    }
  };

  const policyKindTitle = (value: string) => policyKinds.find((item) => item.value === value)?.title ?? value;
  const relatedTitle = (value: string) => relatedKinds.find((item) => item.value === value)?.title ?? value;
  const productName = (id: string) => allProducts.find((item) => item.id === id)?.name ?? id;
  const candidateProducts = useMemo(() => allProducts.filter((item) => item.id !== productId), [allProducts, productId]);
  const activeCategoryId = form.categoryId;
  const isGram = (product?.salesUnit ?? form.salesUnit) === 'Gram';
  const formDirty = Boolean(product && JSON.stringify(form) !== JSON.stringify(formFromProduct(product)));

  if (loading) return <PageLoading label="در حال بارگذاری محصول…" />;
  if (error) return <PageError message={error} onRetry={() => { setLoading(true); void load().finally(() => setLoading(false)); }} />;

  return (
    <div className={`page ${styles.page}`}>
      <div className={styles.stickyBar}>
        <div className={styles.titleRow}>
          <Link
            to="/catalog"
            onClick={(event) => {
              if (!formDirty) return;
              event.preventDefault();
              setDiscardChangesOpen(true);
            }}
            className="button button-secondary button-icon"
            aria-label="بازگشت به محصولات"
            title="بازگشت"
          >
            <ArrowRight aria-hidden="true" />
          </Link>
          <div>
            <h1>{isNew ? 'محصول تازه' : product?.name ?? 'ویرایش محصول'}</h1>
            <p>{isNew ? 'مشخصات پایه را وارد کنید؛ سپس تصویر و قیمت را کامل کنید.' : product?.statusTitle}</p>
          </div>
        </div>
        <div className={styles.barActions}>
          {!isNew && productId && (
            <>
              {product?.status !== 'Published' && (
                <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => {
                  if (window.confirm(`انتشار «${product?.name}» انجام شود؟`)) void runDirect('انتشار', () => publishProduct(productId));
                }}><Send aria-hidden="true" /> انتشار</button>
              )}
              {product?.status !== 'Archived' && (
                <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => {
                  if (window.confirm(`آرشیو «${product?.name}» انجام شود؟`)) void runDirect('آرشیو', () => archiveProduct(productId));
                }}><Archive aria-hidden="true" /> آرشیو</button>
              )}
            </>
          )}
          <button type="button" className="button" onClick={save} disabled={saving || uploading}>
            {saving ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Save aria-hidden="true" />}
            ذخیرهٔ محصول
          </button>
        </div>
      </div>

      {formError && <p className={styles.error} role="alert">{formError}</p>}

      {validationIssues.length > 0 && (
        <section className={styles.error} aria-label="خطاهای اعتبارسنجی">
          {(['details', 'price', 'images', 'relations', 'discounts'] as Tab[]).map((issueTab) => {
            const tabIssues = validationIssues.filter((issue) => issue.tab === issueTab);
            if (tabIssues.length === 0) return null;
            const tabTitle = ({ details: 'مشخصات', price: 'قیمت و تعداد', images: 'تصاویر', relations: 'بسته و مرتبط', discounts: 'تخفیف‌ها' } satisfies Record<Tab, string>)[issueTab];
            return (
              <div key={issueTab}>
                <h3>{tabTitle}</h3>
                <ul>
                  {tabIssues.map((issue) => (
                    <li key={issue.fieldId}>
                      <button type="button" onClick={() => { setTab(issue.tab); setFocusFieldId(issue.fieldId); }}>
                        {issue.label}: {issue.message}
                      </button>
                    </li>
                  ))}
                </ul>
              </div>
            );
          })}
        </section>
      )}

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های محصول">
        {([
          ['details', 'مشخصات'],
          ['price', 'قیمت و تعداد'],
          ['images', 'تصاویر'],
          ['relations', 'بسته و مرتبط'],
          ['discounts', 'تخفیف‌ها']
        ] as Array<[Tab, string]>).map(([value, title]) => (
          <button key={value} type="button" role="tab" aria-selected={tab === value} className={tab === value ? styles.activeTab : styles.tab} onClick={() => setTab(value)}>{title}</button>
        ))}
      </div>

      {tab === 'details' && (
        <section className={styles.panel} aria-label="مشخصات محصول">
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="product-name">نام محصول</label>
              <input id="product-name" value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} />
            </div>
            <div className="field">
              <label htmlFor="product-category">دسته</label>
              <select id="product-category" value={activeCategoryId} onChange={(event) => setForm({ ...form, categoryId: event.target.value })}>
                <option value="">انتخاب دسته</option>
                {categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
              </select>
            </div>
            {isNew && (
              <div className="field">
                <label htmlFor="product-unit">واحد فروش</label>
                <select id="product-unit" value={form.salesUnit} onChange={(event) => setForm({ ...form, salesUnit: event.target.value })}>
                  {units.map((unit) => <option key={unit.value} value={unit.value}>{unit.title}</option>)}
                </select>
              </div>
            )}
            <div className={`field ${styles.full}`}>
              <label htmlFor="product-description">توضیح</label>
              <textarea id="product-description" value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} />
            </div>
            {!isNew && (
              <div className={`field ${styles.full}`}>
                <label htmlFor="product-return-policy">
                  <input
                    id="product-return-policy"
                    type="checkbox"
                    checked={form.nonReturnable}
                    onChange={(event) => setForm({ ...form, nonReturnable: event.target.checked })}
                  />{' '}
                  این کالا برای انصراف از خرید مرجوع نمی‌شود
                </label>
                <p className="muted">
                  برای مواد غذایی، فاسدشدنی و بهداشتی فعال کنید: کالا فقط در صورت معیوب، اشتباه یا آسیب‌دیده بودن
                  و حداکثر ۲۴ ساعت پس از تحویل با تصویر پذیرفته می‌شود. تنظیم هنگام ثبت سفارش روی همان سفارش قفل می‌شود.
                </p>
              </div>
            )}
          </div>
          {!isNew && productId && (
            <div className={styles.inlineActions}>
              <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => void runDirect('ذخیرهٔ مشخصات', () => updateProductDetails(productId, form.name.trim(), form.description.trim()))}>ذخیرهٔ عنوان و توضیح</button>
              <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => void runDirect('ذخیرهٔ دسته', () => changeProductCategory(productId, form.categoryId || null))}>ذخیرهٔ دسته</button>
            </div>
          )}
        </section>
      )}

      {tab === 'price' && (
        <section className={styles.panel} aria-label="قیمت و تعداد">
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="product-price">قیمت واحد</label>
              <input id="product-price" type="number" min="0" step="any" value={form.price} onChange={(event) => setForm({ ...form, price: Number(event.target.value) })} />
            </div>
            <div className="field">
              <label htmlFor="product-min">{isGram ? 'حداقل وزن (گرم)' : 'حداقل تعداد'}</label>
              <input id="product-min" type="number" min="1" step="1" value={form.minimumQuantity} onChange={(event) => setForm({ ...form, minimumQuantity: Number(event.target.value) })} />
            </div>
            <div className="field">
              <label htmlFor="product-step">{isGram ? 'گام وزن (گرم)' : 'گام تعداد'}</label>
              <input id="product-step" type="number" min="1" step="1" value={form.quantityIncrement} onChange={(event) => setForm({ ...form, quantityIncrement: Number(event.target.value) })} />
            </div>
          </div>

          <h3 className={styles.sectionTitle}>پله‌های تخفیف تعداد</h3>
          <div className={styles.tierList}>
            {tiers.map((tier, index) => (
              <div className={styles.tierRow} key={`${tier.minimumQuantity}-${index}`}>
                <div className="field">
                  <label>حداقل تعداد</label>
                  <input type="number" min="1" step="1" value={tier.minimumQuantity} onChange={(event) => setTiers((current) => current.map((item, itemIndex) => itemIndex === index ? { ...item, minimumQuantity: Number(event.target.value) } : item))} />
                </div>
                <div className="field">
                  <label>درصد تخفیف</label>
                  <input type="number" min="0" max="100" step="any" value={tier.percentage} onChange={(event) => setTiers((current) => current.map((item, itemIndex) => itemIndex === index ? { ...item, percentage: Number(event.target.value) } : item))} />
                </div>
                <button type="button" className="button button-secondary button-icon" onClick={() => setTiers((current) => current.filter((_, itemIndex) => itemIndex !== index))} aria-label="حذف پله"><Trash2 aria-hidden="true" /></button>
              </div>
            ))}
            <button type="button" className="button button-secondary" onClick={() => setTiers((current) => [...current, { minimumQuantity: 1, percentage: 5 }])}><Plus aria-hidden="true" /> افزودن پله</button>
          </div>

          {!isNew && productId && (
            <div className={styles.advanced}>
              <h3 className={styles.sectionTitle}>اقدام‌های مستقیم</h3>
              <p className="muted">این دکمه‌ها فقط همان بخش را تغییر می‌دهند و برای ثبت دلیل تغییر قیمت به کار می‌روند.</p>
              <div className={styles.inlineActions}>
                <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => void runDirect('ذخیرهٔ پله‌های تخفیف', () => changeDiscountTiers(productId, tiers))}>ذخیرهٔ پله‌ها</button>
                {isGram && <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => void runDirect('ذخیرهٔ سیاست وزن', () => changeWeightQuantityPolicy(productId, form.minimumQuantity, form.quantityIncrement))}>ذخیرهٔ سیاست وزن</button>}
              </div>
              <div className={styles.priceChange}>
                <div className="field">
                  <label htmlFor="price-reason">دلیل تغییر قیمت</label>
                  <input id="price-reason" value={priceReason} onChange={(event) => setPriceReason(event.target.value)} placeholder="مثلاً افزایش قیمت تأمین‌کننده" />
                </div>
                <button type="button" className="button button-secondary" disabled={actionBusy !== null || !priceReason.trim()} onClick={() => void runDirect('ثبت تغییر قیمت', () => changeProductPrice(productId, form.price, priceReason.trim()))}>ثبت قیمت با دلیل</button>
              </div>
            </div>
          )}

          {!isNew && product && product.priceHistory.length > 0 && (
            <div className={styles.history}>
              <h3 className={styles.sectionTitle}>تاریخچهٔ قیمت</h3>
              <ul>
                {product.priceHistory.slice(0, 8).map((item, index) => (
                  <li key={`${item.effectiveFrom}-${index}`}>
                    <span>{formatMoney(item.pricePerUnit)}</span>
                    <small>{formatDate(item.effectiveFrom)} — {item.reason || 'بدون دلیل'}</small>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </section>
      )}

      {tab === 'images' && (
        <section className={styles.panel} aria-label="تصاویر محصول">
          <div className={styles.uploadBox}>
            <ImagePlus aria-hidden="true" />
            <div>
              <h3>افزودن تصویر</h3>
              <p className="muted">JPEG، PNG، WebP یا GIF تا ۵ مگابایت.</p>
            </div>
            <div className="field">
              <label htmlFor="image-alt">متن جایگزین</label>
              <input id="image-alt" value={imageAlt} onChange={(event) => setImageAlt(event.target.value)} />
            </div>
            {!isNew && (
              <label className={styles.check}>
                <input type="checkbox" checked={imageDefault} onChange={(event) => setImageDefault(event.target.checked)} />
                تصویر پیش‌فرض شود
              </label>
            )}
            <label className="button button-secondary">
              {uploading ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <ImagePlus aria-hidden="true" />}
              انتخاب و بارگذاری
              <input type="file" accept={IMAGE_TYPES.join(',')} className="visually-hidden" onChange={(event) => { void uploadAndAttach(event.target.files?.[0]); event.target.value = ''; }} disabled={uploading} />
            </label>
          </div>

          {isNew ? (
            form.imageUrl ? <img className={styles.singleImage} src={mediaUrl(form.imageUrl)} alt={form.imageAlternativeText} /> : <p className="muted">پس از بارگذاری، تصویر با ذخیرهٔ محصول ثبت می‌شود.</p>
          ) : (
            <>
              <div className={styles.urlRow}>
                <div className="field">
                  <label htmlFor="image-url">افزودن با نشانی</label>
                  <input id="image-url" dir="ltr" value={imageUrl} onChange={(event) => setImageUrl(event.target.value)} placeholder="https://…" />
                </div>
                <button type="button" className="button button-secondary" disabled={actionBusy !== null || !isHttpUrl(imageUrl)} onClick={() => {
                  if (productId) void runDirect('افزودن تصویر', async () => {
                    await addProductImage(productId, imageUrl.trim(), imageAlt || form.name, imageDefault);
                    setImageUrl('');
                  });
                }}>افزودن</button>
              </div>
              <div className={styles.gallery}>
                {product?.images.length ? product.images.map((image) => (
                  <article key={image.id} className={styles.galleryItem}>
                    <img src={mediaUrl(image.url)} alt={image.alternativeText} />
                    <div>
                      <small>{image.alternativeText || 'بدون متن جایگزین'}</small>
                      {image.isDefault && <span className={styles.defaultBadge}><Star aria-hidden="true" /> پیش‌فرض</span>}
                    </div>
                    <div className={styles.galleryActions}>
                      {!image.isDefault && productId && <button type="button" className="button button-secondary" disabled={actionBusy !== null} onClick={() => void runDirect('تعیین تصویر پیش‌فرض', () => setDefaultProductImage(productId, image.id))}>پیش‌فرض</button>}
                      {productId && <button type="button" className="button button-danger" disabled={actionBusy !== null} onClick={() => {
                        if (window.confirm('این تصویر از گالری حذف شود؟')) void runDirect('حذف تصویر', () => removeProductImage(productId, image.id));
                      }}>حذف</button>}
                    </div>
                  </article>
                )) : <p className="muted">هنوز تصویری برای این محصول ثبت نشده است.</p>}
              </div>
            </>
          )}
        </section>
      )}

      {tab === 'relations' && (
        <section className={styles.panel} aria-label="بسته و محصولات مرتبط">
          <h3 className={styles.sectionTitle}>محصولات مرتبط</h3>
          <div className={styles.addRow}>
            <select value={relationId} onChange={(event) => setRelationId(event.target.value)} aria-label="محصول مرتبط">
              <option value="">انتخاب محصول</option>
              {candidateProducts.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select>
            <select value={relationKind} onChange={(event) => setRelationKind(event.target.value)} aria-label="نوع ارتباط">
              {relatedKinds.map((kind) => <option key={kind.value} value={kind.value}>{kind.title}</option>)}
            </select>
            <button type="button" className="button" disabled={actionBusy !== null || !relationId || !productId} onClick={() => {
              if (productId) void runDirect('افزودن محصول مرتبط', async () => {
                await addRelatedProduct(productId, relationId, relationKind);
                setRelationId('');
              });
            }}><Plus aria-hidden="true" /> افزودن</button>
          </div>
          <ul className={styles.relationList}>
            {product?.relatedProducts.length ? product.relatedProducts.map((item) => (
              <li key={item.id}>
                <span>{productName(item.productId)} <small>({relatedTitle(item.kind)})</small></span>
                <button type="button" className="button button-secondary button-icon" disabled={actionBusy !== null} onClick={() => {
                  if (productId) void runDirect('حذف محصول مرتبط', () => removeRelatedProduct(productId, item.id));
                }} aria-label="حذف ارتباط"><Trash2 aria-hidden="true" /></button>
              </li>
            )) : <li className="muted">ارتباطی ثبت نشده است.</li>}
          </ul>

          <h3 className={styles.sectionTitle}>اجزای بسته</h3>
          <div className={styles.addRow}>
            <select value={bundleId} onChange={(event) => setBundleId(event.target.value)} aria-label="محصول سازندهٔ بسته">
              <option value="">انتخاب محصول</option>
              {candidateProducts.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select>
            <input type="number" min="0.01" step="any" value={bundleQuantity} onChange={(event) => setBundleQuantity(event.target.value)} aria-label="تعداد در بسته" />
            <button type="button" className="button" disabled={actionBusy !== null || !bundleId || !productId || !(Number(bundleQuantity) > 0)} onClick={() => {
              if (productId) void runDirect('افزودن جزء بسته', async () => {
                await addBundleItem(productId, bundleId, Number(bundleQuantity));
                setBundleId('');
              });
            }}><Plus aria-hidden="true" /> افزودن</button>
          </div>
          <ul className={styles.relationList}>
            {product?.bundleItems.length ? product.bundleItems.map((item) => (
              <li key={item.productId}><span>{item.name ?? productName(item.productId)} <small>× {formatNumber(item.quantity)}</small></span><span className="muted">حذف از API پشتیبانی نمی‌شود</span></li>
            )) : <li className="muted">جزئی ثبت نشده است.</li>}
          </ul>

          <h3 className={styles.sectionTitle}>برچسب‌ها</h3>
          <div className="field">
            <label htmlFor="tags">برچسب‌ها را با ویرگول جدا کنید</label>
            <textarea id="tags" value={tagsText} onChange={(event) => setTagsText(event.target.value)} rows={3} />
          </div>
          <button type="button" className="button button-secondary" disabled={actionBusy !== null || !productId} onClick={() => {
            if (productId) void runDirect('ذخیرهٔ برچسب‌ها', () => replaceProductTags(productId, tagsText.split(/[,،]/).map((tag) => tag.trim()).filter(Boolean)));
          }}>ذخیرهٔ برچسب‌ها</button>
        </section>
      )}

      {tab === 'discounts' && (
        <section className={styles.panel} aria-label="سیاست‌های تخفیف">
          <h3 className={styles.sectionTitle}>سیاست‌های ثبت‌شده</h3>
          <ul className={styles.policyList}>
            {product?.discountPolicies.length ? product.discountPolicies.map((policy) => (
              <li key={policy.id}>
                <div>
                  <strong>{policy.name}</strong>
                  <small>{policyKindTitle(policy.kind)} — {policy.type === 'Percentage' ? `${formatNumber(policy.value)}٪` : formatMoney(policy.value)} — از {formatDate(policy.startsAt)}</small>
                </div>
                <button type="button" className="button button-danger button-icon" disabled={actionBusy !== null} onClick={() => {
                  if (productId && window.confirm(`تخفیف «${policy.name}» حذف شود؟`)) void runDirect('حذف تخفیف', () => removeDiscountPolicy(productId, policy.id));
                }} aria-label="حذف تخفیف"><Trash2 aria-hidden="true" /></button>
              </li>
            )) : <li className="muted">سیاستی ثبت نشده است.</li>}
          </ul>

          <h3 className={styles.sectionTitle}>افزودن سیاست</h3>
          <div className={styles.formGrid}>
            <div className="field"><label htmlFor="policy-name">نام</label><input id="policy-name" value={policyName} onChange={(event) => setPolicyName(event.target.value)} /></div>
            <div className="field"><label htmlFor="policy-kind">نوع</label><select id="policy-kind" value={policyKind} onChange={(event) => setPolicyKind(event.target.value)}>{policyKinds.map((kind) => <option key={kind.value} value={kind.value}>{kind.title}</option>)}</select></div>
            <div className="field"><label htmlFor="policy-type">محاسبه</label><select id="policy-type" value={policyType} onChange={(event) => setPolicyType(event.target.value)}><option value="Percentage">درصدی</option><option value="FixedAmount">مبلغ ثابت</option></select></div>
            <div className="field"><label htmlFor="policy-value">مقدار</label><input id="policy-value" type="number" min="0" step="any" value={policyValue} onChange={(event) => setPolicyValue(event.target.value)} /></div>
            <div className="field"><label htmlFor="policy-starts">شروع</label><input id="policy-starts" type="datetime-local" value={policyStarts} onChange={(event) => { setPolicyStarts(event.target.value); setPolicyEndError(null); }} /></div>
            <div className="field"><label htmlFor="policy-ends">پایان</label><input id="policy-ends" type="datetime-local" value={policyEnds} aria-invalid={policyEndError !== null} aria-describedby={policyEndError ? 'policy-ends-error' : undefined} onChange={(event) => { setPolicyEnds(event.target.value); setPolicyEndError(null); }} />{policyEndError && <p id="policy-ends-error" className={styles.error} role="alert">{policyEndError}</p>}</div>
            <div className="field"><label htmlFor="policy-minimum">حداقل تعداد</label><input id="policy-minimum" type="number" min="0" step="1" value={policyMinimum} onChange={(event) => setPolicyMinimum(event.target.value)} /></div>
            <div className="field"><label htmlFor="policy-priority">اولویت</label><input id="policy-priority" type="number" step="1" value={policyPriority} onChange={(event) => setPolicyPriority(event.target.value)} /></div>
          </div>
          <label className={styles.check}><input type="checkbox" checked={policyStackable} onChange={(event) => setPolicyStackable(event.target.checked)} /> با سایر تخفیف‌ها قابل جمع است</label>
          <button type="button" className="button" disabled={actionBusy !== null || !productId || !policyName.trim() || !(Number(policyValue) > 0)} onClick={() => {
            const startsAt = new Date(policyStarts).getTime();
            const endsAt = policyEnds ? new Date(policyEnds).getTime() : null;
            if (endsAt !== null && endsAt < startsAt) {
              setPolicyEndError('زمان پایان نمی‌تواند پیش از زمان شروع باشد.');
              return;
            }
            setPolicyEndError(null);
            if (productId) void runDirect('افزودن تخفیف', async () => {
              await addDiscountPolicy(productId, {
                name: policyName.trim(),
                kind: policyKind,
                type: policyType,
                value: Number(policyValue),
                startsAt: new Date(policyStarts).toISOString(),
                endsAt: policyEnds ? new Date(policyEnds).toISOString() : null,
                minimumQuantity: policyMinimum ? Number(policyMinimum) : null,
                priority: Number(policyPriority) || 0,
                isStackable: policyStackable
              });
              setPolicyName('');
            });
          }}><Plus aria-hidden="true" /> افزودن سیاست</button>
        </section>
      )}
      <ConfirmDialog
        open={discardChangesOpen}
        title="تغییرات ذخیره‌نشده"
        description="اگر خارج شوید، تغییرات این فرم ذخیره نمی‌شوند."
        confirmLabel="خروج بدون ذخیره"
        cancelLabel="ادامهٔ ویرایش"
        onClose={() => setDiscardChangesOpen(false)}
        onConfirm={() => navigate('/catalog')}
      />
    </div>
  );
}

function toLocalDateTime(): string {
  const date = new Date();
  const offset = date.getTimezoneOffset();
  return new Date(date.getTime() - offset * 60_000).toISOString().slice(0, 16);
}
