import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Edit, ImagePlus, LoaderCircle, Plus, Save, X } from 'lucide-react';
import { listCategories } from '../../api/resources/catalog/actions/listCategories';
import { createCategory } from '../../api/resources/catalog/actions/createCategory';
import { updateCategory } from '../../api/resources/catalog/actions/updateCategory';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type { CatalogCategory } from '../../api/resources/catalog/types';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatNumber } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import { isHttpUrl, isRequired } from '../../lib/validation';
import styles from './CategoriesPage.module.css';

const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];

interface CategoryForm {
  name: string;
  slug: string;
  icon: string;
  imageUrl: string;
  imageAlternativeText: string;
  description: string;
  parentId: string;
  displayOrder: number;
  isActive: boolean;
}

const emptyForm: CategoryForm = {
  name: '',
  slug: '',
  icon: 'leaf',
  imageUrl: '',
  imageAlternativeText: '',
  description: '',
  parentId: '',
  displayOrder: 0,
  isActive: true
};

export function CategoriesPage() {
  const { notify } = useToast();
  const [categories, setCategories] = useState<CatalogCategory[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [form, setForm] = useState<CategoryForm>(emptyForm);
  const [formOpen, setFormOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const load = async (signal?: AbortSignal) => {
    const result = await listCategories(signal);
    setCategories(result);
  };

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    load(controller.signal)
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error ? cause.message : 'بارگذاری دسته‌ها انجام نشد.');
      })
      .finally(() => setLoading(false));
    return () => controller.abort();
  }, []);

  const startNew = () => {
    setEditingId(null);
    setForm(emptyForm);
    setFormError(null);
    setFormOpen(true);
  };

  const startEdit = (category: CatalogCategory) => {
    setEditingId(category.id);
    setForm({
      name: category.name,
      slug: category.slug,
      icon: category.icon,
      imageUrl: category.imageUrl ?? '',
      imageAlternativeText: category.imageAlternativeText ?? '',
      description: category.description ?? '',
      parentId: category.parentId ?? '',
      displayOrder: category.displayOrder,
      isActive: category.isActive
    });
    setFormError(null);
    setFormOpen(true);
  };

  const close = () => {
    if (saving || uploading) return;
    setFormOpen(false);
    setEditingId(null);
    setForm(emptyForm);
  };

  const save = async () => {
    setFormError(null);
    if (!isRequired(form.name)) { setFormError('نام دسته را وارد کنید.'); return; }
    if (!isRequired(form.slug)) { setFormError('نشانی دسته را وارد کنید.'); return; }
    if (!isRequired(form.icon)) { setFormError('نام آیکن را وارد کنید.'); return; }
    if (form.imageUrl && !isHttpUrl(form.imageUrl)) { setFormError('نشانی تصویر باید http یا https باشد.'); return; }

    const input = {
      name: form.name.trim(),
      slug: form.slug.trim(),
      icon: form.icon.trim(),
      imageUrl: form.imageUrl.trim() || null,
      imageAlternativeText: form.imageAlternativeText.trim() || null,
      description: form.description.trim() || null,
      parentId: form.parentId || null,
      displayOrder: Number(form.displayOrder) || 0,
      isActive: form.isActive
    };

    setSaving(true);
    let saveSucceeded = false;
    let removedImage = false;
    try {
      if (editingId) {
        const categoryId = editingId;
        const original = categories.find((category) => category.id === categoryId);
        removedImage = Boolean(original?.imageUrl) && input.imageUrl === null;
        const nameOnlyUpdate = original !== undefined
          && input.name !== original.name
          && input.slug === original.slug
          && input.icon === original.icon
          && input.imageUrl === (original.imageUrl ?? null)
          && input.imageAlternativeText === (original.imageAlternativeText ?? null)
          && input.description === (original.description ?? null)
          && input.parentId === (original.parentId ?? null)
          && input.displayOrder === original.displayOrder
          && input.isActive === original.isActive;

        await updateCategory(categoryId, input);
        saveSucceeded = true;
        if (nameOnlyUpdate) {
          setCategories((current) => current.map((category) => category.id === categoryId
            ? { ...category, name: input.name }
            : category));
        } else {
          await load();
        }
      } else {
        await createCategory(input);
        saveSucceeded = true;
        await load();
      }
      notify(editingId ? 'دسته ذخیره شد.' : 'دسته ساخته شد.', 'success');
      setFormOpen(false);
      setEditingId(null);
      setForm(emptyForm);
    } catch (cause) {
      setFormError(saveSucceeded
        ? removedImage
          ? 'تصویر دسته ذخیره شد، اما بارگذاری دوبارهٔ دسته‌بندی‌ها ناموفق بود.'
          : 'تغییرات ذخیره شد، اما بارگذاری دوبارهٔ دسته‌بندی‌ها ناموفق بود.'
        : cause instanceof Error ? cause.message : 'ذخیرهٔ دسته انجام نشد.');
    } finally {
      setSaving(false);
    }
  };

  const upload = async (file: File | undefined) => {
    if (!file) return;
    if (!IMAGE_TYPES.includes(file.type)) { setFormError('فقط تصویر JPEG، PNG، WebP یا GIF مجاز است.'); return; }
    if (file.size > MAX_IMAGE_BYTES) { setFormError('حجم تصویر نباید بیشتر از ۵ مگابایت باشد.'); return; }
    setUploading(true);
    setFormError(null);
    try {
      const uploaded = await uploadImage(file);
      setForm((current) => ({ ...current, imageUrl: uploaded.url }));
      notify('تصویر دسته بارگذاری شد.', 'success');
    } catch (cause) {
      setFormError(cause instanceof Error ? cause.message : 'بارگذاری تصویر انجام نشد.');
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>دسته‌بندی‌ها</h1>
          <p>{formatNumber(categories.length)} دسته ثبت شده است.</p>
        </div>
        <div className={styles.headerActions}>
          <Link className="button button-secondary" to="/catalog"><ArrowRight aria-hidden="true" /> محصولات</Link>
          <button type="button" className="button" onClick={startNew}><Plus aria-hidden="true" /> دستهٔ تازه</button>
        </div>
      </header>

      {loading ? <PageLoading label="در حال بارگذاری دسته‌ها…" /> : error ? (
        <PageError message={error} onRetry={() => { setLoading(true); void load().finally(() => setLoading(false)); }} />
      ) : (
        <div className={styles.layout}>
          <div className={styles.tableWrap}>
            <table className={styles.table}>
              <thead><tr><th>نام</th><th>نشانی</th><th>ترتیب</th><th>وضعیت</th><th><span className="visually-hidden">عملیات</span></th></tr></thead>
              <tbody>
                {categories.map((category) => (
                  <tr key={category.id}>
                    <td data-label="نام">
                      <strong>{category.name}</strong>
                      <small>{category.parentId ? `زیرمجموعهٔ ${categories.find((item) => item.id === category.parentId)?.name ?? '—'}` : 'دستهٔ اصلی'}</small>
                    </td>
                    <td data-label="نشانی"><bdi>{category.slug}</bdi></td>
                    <td data-label="ترتیب">{formatNumber(category.displayOrder)}</td>
                    <td data-label="وضعیت"><span className={category.isActive ? styles.active : styles.inactive}>{category.isActive ? 'فعال' : 'غیرفعال'}</span></td>
                    <td data-label="عملیات"><button type="button" className="button button-secondary button-icon" onClick={() => startEdit(category)} aria-label={`ویرایش ${category.name}`}><Edit aria-hidden="true" /></button></td>
                  </tr>
                ))}
              </tbody>
            </table>
            {categories.length === 0 && <p className={styles.empty}>دسته‌ای ثبت نشده است.</p>}
          </div>

          {formOpen && (
            <aside className={styles.editor} aria-labelledby="category-editor-title">
              <div className={styles.editorHead}>
                <h2 id="category-editor-title">{editingId ? 'ویرایش دسته' : 'دستهٔ تازه'}</h2>
                <button type="button" className="button button-secondary button-icon" onClick={close} aria-label="بستن فرم"><X aria-hidden="true" /></button>
              </div>
              <div className={styles.form}>
                <div className="field"><label htmlFor="category-name">نام</label><input id="category-name" value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} /></div>
                <div className="field"><label htmlFor="category-slug">نشانی</label><input id="category-slug" dir="ltr" value={form.slug} onChange={(event) => setForm({ ...form, slug: event.target.value })} /></div>
                <div className="field"><label htmlFor="category-icon">آیکن</label><input id="category-icon" dir="ltr" value={form.icon} onChange={(event) => setForm({ ...form, icon: event.target.value })} /><span className="hint">نام آیکن از کتابخانهٔ فروشگاه.</span></div>
                <div className="field"><label htmlFor="category-parent">دستهٔ والد</label><select id="category-parent" value={form.parentId} onChange={(event) => setForm({ ...form, parentId: event.target.value })}><option value="">بدون والد</option>{categories.filter((item) => item.id !== editingId).map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></div>
                <div className="field"><label htmlFor="category-order">ترتیب نمایش</label><input id="category-order" type="number" step="1" value={form.displayOrder} onChange={(event) => setForm({ ...form, displayOrder: Number(event.target.value) })} /></div>
                <div className="field"><label htmlFor="category-description">توضیح</label><textarea id="category-description" rows={3} value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} /></div>
                <div className="field"><label htmlFor="category-image">نشانی تصویر</label><input id="category-image" dir="ltr" value={form.imageUrl} onChange={(event) => setForm({ ...form, imageUrl: event.target.value })} placeholder="https://…" /></div>
                <label className="button button-secondary">
                  {uploading ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <ImagePlus aria-hidden="true" />}
                  بارگذاری تصویر
                  <input type="file" accept={IMAGE_TYPES.join(',')} className="visually-hidden" onChange={(event) => { void upload(event.target.files?.[0]); event.target.value = ''; }} disabled={uploading} />
                </label>
                {form.imageUrl && <div className={styles.imagePreview}>
                  <img className={styles.preview} src={mediaUrl(form.imageUrl)} alt="" />
                  <button type="button" className="button button-ghost" onClick={() => setForm((current) => ({ ...current, imageUrl: '' }))} disabled={saving || uploading}>حذف تصویر</button>
                </div>}
                <div className="field"><label htmlFor="category-alt">متن جایگزین تصویر</label><input id="category-alt" value={form.imageAlternativeText} onChange={(event) => setForm({ ...form, imageAlternativeText: event.target.value })} /></div>
                <label className={styles.check}><input type="checkbox" checked={form.isActive} onChange={(event) => setForm({ ...form, isActive: event.target.checked })} /> دسته فعال باشد</label>
                {formError && <p className={styles.error} role="alert">{formError}</p>}
                <button type="button" className="button" onClick={save} disabled={saving || uploading}>
                  {saving ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Save aria-hidden="true" />}
                  ذخیره
                </button>
              </div>
            </aside>
          )}
        </div>
      )}
    </div>
  );
}
