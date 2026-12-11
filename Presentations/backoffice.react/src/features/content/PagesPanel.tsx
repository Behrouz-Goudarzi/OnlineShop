import { useRef, useState, type FormEvent } from 'react';
import { Archive, Eye, LoaderCircle, Pencil, Plus, Send, Undo2, Upload } from 'lucide-react';
import { createPage } from '../../api/resources/content/actions/createPage';
import { updatePage } from '../../api/resources/content/actions/updatePage';
import { changePageStatus, type PageStatusCommand } from '../../api/resources/content/actions/changePageStatus';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import type { ContentPageInput, ContentPageItem } from '../../api/resources/content/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDateTime } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import { MarkdownPreview } from './MarkdownPreview';
import {
  isValidSlug,
  optionLabel,
  pageKindOptions,
  placementOptions,
  publicationStatusLabel
} from './contentLabels';
import styles from './ContentPage.module.css';

interface PageDraft {
  title: string;
  slug: string;
  kind: number;
  body: string;
  summary: string;
  coverImageUrl: string;
  seoTitle: string;
  seoDescription: string;
  placement: number;
  productId: string;
  isFeatured: boolean;
  sortOrder: string;
}

function emptyDraft(): PageDraft {
  return {
    title: '',
    slug: '',
    kind: 1,
    body: '',
    summary: '',
    coverImageUrl: '',
    seoTitle: '',
    seoDescription: '',
    placement: 1,
    productId: '',
    isFeatured: false,
    sortOrder: '0'
  };
}

function draftFrom(page: ContentPageItem): PageDraft {
  return {
    title: page.title,
    slug: page.slug,
    kind: page.kind,
    body: page.body,
    summary: page.summary ?? '',
    coverImageUrl: page.coverImageUrl ?? '',
    seoTitle: page.seoTitle ?? '',
    seoDescription: page.seoDescription ?? '',
    placement: page.placement,
    productId: page.productId ?? '',
    isFeatured: page.isFeatured,
    sortOrder: String(page.sortOrder)
  };
}

interface PagesPanelProps {
  pages: ContentPageItem[];
  loading: boolean;
  error: string | null;
  onChanged: () => void;
}

export function PagesPanel({ pages, loading, error, onChanged }: PagesPanelProps) {
  const { notify } = useToast();
  const [editing, setEditing] = useState<ContentPageItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<PageDraft>(emptyDraft);
  const [showPreview, setShowPreview] = useState(false);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [uploadBusy, setUploadBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const openCreate = () => {
    setEditing(null);
    setCreating(true);
    setDraft(emptyDraft());
    setShowPreview(false);
    setFormError(null);
  };

  const openEdit = (page: ContentPageItem) => {
    setEditing(page);
    setCreating(false);
    setDraft(draftFrom(page));
    setShowPreview(false);
    setFormError(null);
  };

  const close = () => {
    setEditing(null);
    setCreating(false);
    setFormError(null);
  };

  const patch = (value: Partial<PageDraft>) => setDraft((current) => ({ ...current, ...value }));

  const uploadCover = async (file: File | undefined) => {
    if (!file) return;
    setUploadBusy(true);
    setFormError(null);
    try {
      const uploaded = await uploadImage(file);
      patch({ coverImageUrl: uploaded.url });
      notify('تصویر کاور بارگذاری شد.', 'success');
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری تصویر انجام نشد.');
    } finally {
      setUploadBusy(false);
    }
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!draft.title.trim()) { setFormError('عنوان صفحه الزامی است.'); return; }
    if (!isValidSlug(draft.slug)) {
      setFormError('نشانی صفحه فقط می‌تواند شامل حرف، رقم، خط تیره، زیرخط و اسلش باشد.');
      return;
    }
    if (!draft.body.trim()) { setFormError('متن صفحه الزامی است.'); return; }

    const payload: ContentPageInput = {
      title: draft.title.trim(),
      slug: draft.slug.trim(),
      kind: draft.kind,
      body: draft.body,
      summary: draft.summary.trim() || null,
      coverImageUrl: draft.coverImageUrl.trim() || null,
      seoTitle: draft.seoTitle.trim() || null,
      seoDescription: draft.seoDescription.trim() || null,
      placement: draft.placement,
      productId: draft.productId.trim() || null,
      isFeatured: draft.isFeatured,
      sortOrder: Number(draft.sortOrder) || 0
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updatePage(editing.id, payload);
        notify(`صفحهٔ «${payload.title}» ذخیره شد.`, 'success');
      } else {
        await createPage(payload);
        notify(`صفحهٔ «${payload.title}» ساخته شد.`, 'success');
      }
      close();
      onChanged();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ صفحه انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const runStatus = async (page: ContentPageItem, command: PageStatusCommand) => {
    if (rowBusyRef.current) return;
    const labels: Record<PageStatusCommand, string> = {
      publish: 'انتشار',
      unpublish: 'لغو انتشار',
      archive: 'بایگانی'
    };
    if (!window.confirm(`${labels[command]} صفحهٔ «${page.title}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(page.id);
    try {
      await changePageStatus(page.id, command);
      notify(`صفحهٔ «${page.title}» ${labels[command]} شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت صفحه انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  return (
    <div className={styles.stack}>
      <div className={styles.toolbar}>
        <button type="button" className="button" onClick={openCreate}>
          <Plus aria-hidden="true" />
          صفحهٔ تازه
        </button>
      </div>

      {loading ? (
        <PageLoading label="در حال بارگذاری صفحه‌ها…" />
      ) : error ? (
        <PageError message={error} />
      ) : pages.length === 0 ? (
        <EmptyState title="صفحه‌ای ثبت نشده است">نخستین صفحهٔ محتوایی را بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>عنوان</th>
                <th>نشانی</th>
                <th>نوع</th>
                <th>جایگاه</th>
                <th>وضعیت</th>
                <th>آخرین ویرایش</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {pages.map((page) => (
                <tr key={page.id}>
                  <td data-label="عنوان"><strong>{page.title}</strong></td>
                  <td data-label="نشانی" dir="ltr">{page.slug}</td>
                  <td data-label="نوع">{optionLabel(pageKindOptions, page.kind)}</td>
                  <td data-label="جایگاه">{optionLabel(placementOptions, page.placement)}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${styles[`status${page.status}`] ?? ''}`}>
                      {publicationStatusLabel(page.status)}
                    </span>
                  </td>
                  <td data-label="آخرین ویرایش">{formatDateTime(page.updatedAt)}</td>
                  <td data-label="عملیات">
                    <div className={styles.rowActions}>
                      <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(page)} aria-label={`ویرایش ${page.title}`} title="ویرایش">
                        <Pencil aria-hidden="true" />
                      </button>
                      {page.status !== 2 && (
                        <button type="button" className="button button-secondary button-icon" onClick={() => void runStatus(page, 'publish')} disabled={rowBusy === page.id} aria-label={`انتشار ${page.title}`} title="انتشار">
                          {rowBusy === page.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Send aria-hidden="true" />}
                        </button>
                      )}
                      {page.status === 2 && (
                        <button type="button" className="button button-secondary button-icon" onClick={() => void runStatus(page, 'unpublish')} disabled={rowBusy === page.id} aria-label={`لغو انتشار ${page.title}`} title="لغو انتشار">
                          <Undo2 aria-hidden="true" />
                        </button>
                      )}
                      {page.status !== 3 && (
                        <button type="button" className="button button-secondary button-icon" onClick={() => void runStatus(page, 'archive')} disabled={rowBusy === page.id} aria-label={`بایگانی ${page.title}`} title="بایگانی">
                          <Archive aria-hidden="true" />
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <SidePanel
        open={creating || editing !== null}
        title={editing ? 'ویرایش صفحه' : 'صفحهٔ تازه'}
        description="Markdown بنویسید و پیش‌نمایش امن بگیرید؛ HTML خام اجرا نمی‌شود."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم صفحهٔ محتوایی" noValidate>
          <div className="field">
            <label htmlFor="page-title">عنوان</label>
            <input id="page-title" value={draft.title} onChange={(event) => patch({ title: event.target.value })} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="page-slug">نشانی (slug)</label>
            <input id="page-slug" value={draft.slug} onChange={(event) => patch({ slug: event.target.value })} dir="ltr" disabled={busy} placeholder="about-us" />
            <span className="hint">حرف، رقم، خط تیره، زیرخط و اسلش مجاز است.</span>
          </div>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="page-kind">نوع</label>
              <select id="page-kind" value={draft.kind} onChange={(event) => patch({ kind: Number(event.target.value) })} disabled={busy}>
                {pageKindOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="page-placement">جایگاه</label>
              <select id="page-placement" value={draft.placement} onChange={(event) => patch({ placement: Number(event.target.value) })} disabled={busy}>
                {placementOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
            </div>
            <div className="field">
              <label htmlFor="page-sort">ترتیب نمایش</label>
              <input id="page-sort" value={draft.sortOrder} onChange={(event) => patch({ sortOrder: event.target.value })} inputMode="numeric" disabled={busy} />
            </div>
          </div>
          <div className="field">
            <label htmlFor="page-summary">خلاصه</label>
            <input id="page-summary" value={draft.summary} onChange={(event) => patch({ summary: event.target.value })} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="page-body">متن (Markdown)</label>
            <textarea id="page-body" value={draft.body} onChange={(event) => patch({ body: event.target.value })} disabled={busy} rows={10} />
          </div>
          <div className={styles.previewToggle}>
            <button type="button" className="button button-secondary" onClick={() => setShowPreview((value) => !value)}>
              <Eye aria-hidden="true" />
              {showPreview ? 'بستن پیش‌نمایش' : 'پیش‌نمایش'}
            </button>
          </div>
          {showPreview && <MarkdownPreview value={draft.body} />}
          <div className="field">
            <label htmlFor="page-cover">نشانی تصویر کاور</label>
            <input id="page-cover" value={draft.coverImageUrl} onChange={(event) => patch({ coverImageUrl: event.target.value })} dir="ltr" disabled={busy} />
            <label className={styles.fileLabel}>
              <Upload aria-hidden="true" />
              {uploadBusy ? 'در حال بارگذاری…' : 'بارگذاری تصویر'}
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp,image/gif"
                className="visually-hidden"
                onChange={(event) => void uploadCover(event.target.files?.[0])}
                disabled={busy || uploadBusy}
              />
            </label>
            {draft.coverImageUrl ? <img className={styles.mediaPreview} src={mediaUrl(draft.coverImageUrl)} alt="Page cover preview" /> : null}
          </div>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="page-seo-title">عنوان سئو</label>
              <input id="page-seo-title" value={draft.seoTitle} onChange={(event) => patch({ seoTitle: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="page-seo-description">توضیح سئو</label>
              <input id="page-seo-description" value={draft.seoDescription} onChange={(event) => patch({ seoDescription: event.target.value })} disabled={busy} />
            </div>
          </div>
          <div className="field">
            <label htmlFor="page-product">شناسهٔ محصول مرتبط (اختیاری)</label>
            <input id="page-product" value={draft.productId} onChange={(event) => patch({ productId: event.target.value })} dir="ltr" disabled={busy} />
          </div>
          <label className={styles.checkbox}>
            <input type="checkbox" checked={draft.isFeatured} onChange={(event) => patch({ isFeatured: event.target.checked })} disabled={busy} />
            <span>نمایش به‌عنوان محتوای ویژه</span>
          </label>
          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ صفحه
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
