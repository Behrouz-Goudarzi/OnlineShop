import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { Archive, ArrowDown, ArrowUp, LoaderCircle, Music, Pencil, Plus, Send, Trash2, Upload } from 'lucide-react';
import { createStory } from '../../api/resources/content/actions/createStory';
import { updateStory } from '../../api/resources/content/actions/updateStory';
import { changeStoryStatus } from '../../api/resources/content/actions/changeStoryStatus';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import { uploadMedia } from '../../api/resources/uploads/actions/uploadMedia';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import type { StoryInput, StoryItem } from '../../api/resources/content/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatNumber } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import { isValidSlug } from './contentLabels';
import styles from './ContentPage.module.css';

interface SlideDraft {
  key: string;
  kind: 'Image' | 'Video';
  mediaUrl: string;
  caption: string;
  durationSeconds: string;
}

interface StoryDraft {
  title: string;
  slug: string;
  summary: string;
  coverImageUrl: string;
  musicUrl: string;
  sortOrder: string;
  slides: SlideDraft[];
  productIds: string[];
}

let slideSequence = 0;

function newSlide(): SlideDraft {
  slideSequence += 1;
  return { key: `slide-${slideSequence}`, kind: 'Image', mediaUrl: '', caption: '', durationSeconds: '5' };
}

function emptyDraft(): StoryDraft {
  return { title: '', slug: '', summary: '', coverImageUrl: '', musicUrl: '', sortOrder: '0', slides: [newSlide()], productIds: [] };
}

function draftFrom(story: StoryItem): StoryDraft {
  return {
    title: story.title,
    slug: story.slug,
    summary: story.summary ?? '',
    coverImageUrl: story.coverImageUrl ?? '',
    musicUrl: story.musicUrl ?? '',
    sortOrder: String(story.sortOrder),
    slides: story.slides.map((slide) => {
      slideSequence += 1;
      return {
        key: `slide-${slideSequence}`,
        kind: slide.kind === 'Video' ? 'Video' : 'Image',
        mediaUrl: slide.mediaUrl,
        caption: slide.caption ?? '',
        durationSeconds: String(slide.durationSeconds)
      };
    }),
    productIds: [...story.productIds]
  };
}

interface StoriesPanelProps {
  stories: StoryItem[];
  loading: boolean;
  error: string | null;
  onChanged: () => void;
}

export function StoriesPanel({ stories, loading, error, onChanged }: StoriesPanelProps) {
  const { notify } = useToast();
  const [editing, setEditing] = useState<StoryItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<StoryDraft>(emptyDraft);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [uploadBusy, setUploadBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const [products, setProducts] = useState<CatalogProductListItem[]>([]);
  const [productTerm, setProductTerm] = useState('');
  const [productChoice, setProductChoice] = useState('');
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const loadProducts = useCallback(async (term: string) => {
    try {
      const result = await listProducts({ pageSize: 30, search: term || undefined });
      setProducts(result.items);
      setProductChoice(result.items[0]?.id ?? '');
    } catch {
      setProducts([]);
    }
  }, []);

  useEffect(() => {
    if (creating || editing) void loadProducts('');
  }, [creating, editing, loadProducts]);

  const openCreate = () => {
    setEditing(null);
    setCreating(true);
    setDraft(emptyDraft());
    setFormError(null);
  };

  const openEdit = (story: StoryItem) => {
    setEditing(story);
    setCreating(false);
    setDraft(draftFrom(story));
    setFormError(null);
  };

  const close = () => {
    setEditing(null);
    setCreating(false);
    setFormError(null);
  };

  const patch = (value: Partial<StoryDraft>) => setDraft((current) => ({ ...current, ...value }));
  const patchSlide = (key: string, value: Partial<SlideDraft>) => {
    setDraft((current) => ({
      ...current,
      slides: current.slides.map((slide) => slide.key === key ? { ...slide, ...value } : slide)
    }));
  };

  const moveSlide = (index: number, direction: -1 | 1) => {
    setDraft((current) => {
      const target = index + direction;
      if (target < 0 || target >= current.slides.length) return current;
      const slides = [...current.slides];
      const [moved] = slides.splice(index, 1);
      if (!moved) return current;
      slides.splice(target, 0, moved);
      return { ...current, slides };
    });
  };

  const uploadTo = async (file: File | undefined, target: 'cover' | 'music' | string, kind: 'Image' | 'Video') => {
    if (!file) return;
    setUploadBusy(true);
    setFormError(null);
    try {
      if (kind === 'Image') {
        const uploaded = await uploadImage(file);
        if (target === 'cover') patch({ coverImageUrl: uploaded.url });
        else patchSlide(target, { mediaUrl: uploaded.url });
      } else {
        const uploaded = await uploadMedia(file);
        if (target === 'music') patch({ musicUrl: uploaded.url });
        else patchSlide(target, { mediaUrl: uploaded.url });
      }
      notify('فایل بارگذاری شد.', 'success');
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری فایل انجام نشد.');
    } finally {
      setUploadBusy(false);
    }
  };

  const addProduct = () => {
    if (!productChoice) return;
    setDraft((current) => current.productIds.includes(productChoice)
      ? current
      : { ...current, productIds: [...current.productIds, productChoice] });
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setFormError(null);
    if (!draft.title.trim()) { setFormError('عنوان استوری الزامی است.'); return; }
    if (!isValidSlug(draft.slug)) { setFormError('نشانی استوری معتبر نیست.'); return; }
    if (draft.slides.length === 0) { setFormError('استوری باید دست‌کم یک فریم داشته باشد.'); return; }
    const missingMedia = draft.slides.findIndex((slide) => !slide.mediaUrl.trim());
    if (missingMedia >= 0) { setFormError(`فریم ${formatNumber(missingMedia + 1)} نشانی رسانه ندارد.`); return; }

    const payload: StoryInput = {
      title: draft.title.trim(),
      slug: draft.slug.trim(),
      summary: draft.summary.trim() || null,
      coverImageUrl: draft.coverImageUrl.trim() || null,
      musicUrl: draft.musicUrl.trim() || null,
      sortOrder: Number(draft.sortOrder) || 0,
      slides: draft.slides.map((slide) => ({
        kind: slide.kind,
        mediaUrl: slide.mediaUrl.trim(),
        caption: slide.caption.trim() || null,
        durationSeconds: Number(slide.durationSeconds) || 5
      })),
      productIds: draft.productIds
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updateStory(editing.id, payload);
        notify(`استوری «${payload.title}» ذخیره شد.`, 'success');
      } else {
        await createStory(payload);
        notify(`استوری «${payload.title}» ساخته شد.`, 'success');
      }
      close();
      onChanged();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ استوری انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const runStatus = async (story: StoryItem, command: 'publish' | 'archive') => {
    if (rowBusyRef.current) return;
    const label = command === 'publish' ? 'انتشار' : 'بایگانی';
    if (!window.confirm(`${label} استوری «${story.title}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(story.id);
    try {
      await changeStoryStatus(story.id, command);
      notify(`استوری «${story.title}» ${label} شد.`, 'success');
      onChanged();
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت استوری انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const productName = (id: string) => products.find((item) => item.id === id)?.name ?? `کالای ${id.slice(0, 8)}`;

  return (
    <div className={styles.stack}>
      <div className={styles.toolbar}>
        <button type="button" className="button" onClick={openCreate}>
          <Plus aria-hidden="true" />
          استوری تازه
        </button>
      </div>

      {loading ? (
        <PageLoading label="در حال بارگذاری استوری‌ها…" />
      ) : error ? (
        <PageError message={error} />
      ) : stories.length === 0 ? (
        <EmptyState title="استوری‌ای ثبت نشده است">نخستین استوری دستور پخت را بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>عنوان</th>
                <th>نشانی</th>
                <th>فریم</th>
                <th>محصول</th>
                <th>وضعیت</th>
                <th><span className="visually-hidden">عملیات</span></th>
              </tr>
            </thead>
            <tbody>
              {stories.map((story) => (
                <tr key={story.id}>
                  <td data-label="عنوان"><strong>{story.title}</strong></td>
                  <td data-label="نشانی" dir="ltr">{story.slug}</td>
                  <td data-label="فریم">{formatNumber(story.slides.length)}</td>
                  <td data-label="محصول">{formatNumber(story.productIds.length)}</td>
                  <td data-label="وضعیت">
                    <span className={`${styles.badge} ${styles[`story${story.status}`] ?? ''}`}>{story.statusTitle}</span>
                  </td>
                  <td data-label="عملیات">
                    <div className={styles.rowActions}>
                      <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(story)} aria-label={`ویرایش ${story.title}`} title="ویرایش">
                        <Pencil aria-hidden="true" />
                      </button>
                      {story.status !== 'Published' && (
                        <button
                          type="button"
                          className="button button-secondary button-icon"
                          onClick={() => void runStatus(story, 'publish')}
                          disabled={rowBusy === story.id || story.productIds.length === 0}
                          aria-label={`انتشار ${story.title}`}
                          title={story.productIds.length === 0 ? 'برای انتشار، دست‌کم یک محصول پیشنهاد دهید.' : 'انتشار'}
                        >
                          {rowBusy === story.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Send aria-hidden="true" />}
                        </button>
                      )}
                      {story.status !== 'Archived' && (
                        <button type="button" className="button button-secondary button-icon" onClick={() => void runStatus(story, 'archive')} disabled={rowBusy === story.id} aria-label={`بایگانی ${story.title}`} title="بایگانی">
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
        title={editing ? 'ویرایش استوری' : 'استوری تازه'}
        description="فریم‌ها به ترتیب پخش می‌شوند و محصولات پیشنهادی در پایان استوری نمایش داده می‌شوند."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم استوری" noValidate>
          <div className="field">
            <label htmlFor="story-title">عنوان</label>
            <input id="story-title" value={draft.title} onChange={(event) => patch({ title: event.target.value })} disabled={busy} />
          </div>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="story-slug">نشانی (slug)</label>
              <input id="story-slug" value={draft.slug} onChange={(event) => patch({ slug: event.target.value })} dir="ltr" disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="story-sort">ترتیب نمایش</label>
              <input id="story-sort" value={draft.sortOrder} onChange={(event) => patch({ sortOrder: event.target.value })} inputMode="numeric" disabled={busy} />
            </div>
          </div>
          <div className="field">
            <label htmlFor="story-summary">خلاصه</label>
            <input id="story-summary" value={draft.summary} onChange={(event) => patch({ summary: event.target.value })} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="story-cover">تصویر کاور</label>
            <input id="story-cover" value={draft.coverImageUrl} onChange={(event) => patch({ coverImageUrl: event.target.value })} dir="ltr" disabled={busy} />
            <label className={styles.fileLabel}>
              <Upload aria-hidden="true" />
              بارگذاری کاور
              <input type="file" accept="image/*" className="visually-hidden" onChange={(event) => void uploadTo(event.target.files?.[0], 'cover', 'Image')} disabled={busy || uploadBusy} />
            </label>
            {draft.coverImageUrl ? <img className={styles.mediaPreview} src={mediaUrl(draft.coverImageUrl)} alt="Cover preview" /> : null}
          </div>
          <div className="field">
            <label htmlFor="story-music">موسیقی پس‌زمینه</label>
            <input id="story-music" value={draft.musicUrl} onChange={(event) => patch({ musicUrl: event.target.value })} dir="ltr" disabled={busy} />
            <label className={styles.fileLabel}>
              <Music aria-hidden="true" />
              بارگذاری موسیقی (MP3/M4A)
              <input type="file" accept="audio/mpeg,audio/mp4" className="visually-hidden" onChange={(event) => void uploadTo(event.target.files?.[0], 'music', 'Video')} disabled={busy || uploadBusy} />
            </label>
          </div>

          <fieldset className={styles.fieldset}>
            <legend>فریم‌ها</legend>
            {draft.slides.map((slide, index) => (
              <div key={slide.key} className={styles.slideCard}>
                <div className={styles.slideHead}>
                  <strong>فریم {formatNumber(index + 1)}</strong>
                  <div className={styles.rowActions}>
                    <button type="button" className="button button-ghost button-icon" onClick={() => moveSlide(index, -1)} disabled={busy || index === 0} aria-label={`جابه‌جایی فریم ${index + 1} به بالا`}>
                      <ArrowUp aria-hidden="true" />
                    </button>
                    <button type="button" className="button button-ghost button-icon" onClick={() => moveSlide(index, 1)} disabled={busy || index === draft.slides.length - 1} aria-label={`جابه‌جایی فریم ${index + 1} به پایین`}>
                      <ArrowDown aria-hidden="true" />
                    </button>
                    <button
                      type="button"
                      className="button button-ghost button-icon"
                      onClick={() => setDraft((current) => ({ ...current, slides: current.slides.filter((item) => item.key !== slide.key) }))}
                      disabled={busy || draft.slides.length <= 1}
                      aria-label={`حذف فریم ${index + 1}`}
                    >
                      <Trash2 aria-hidden="true" />
                    </button>
                  </div>
                </div>
                <div className={styles.formGrid}>
                  <div className="field">
                    <label htmlFor={`slide-kind-${slide.key}`}>نوع</label>
                    <select id={`slide-kind-${slide.key}`} value={slide.kind} onChange={(event) => patchSlide(slide.key, { kind: event.target.value === 'Video' ? 'Video' : 'Image' })} disabled={busy}>
                      <option value="Image">تصویر</option>
                      <option value="Video">ویدئو</option>
                    </select>
                  </div>
                  <div className="field">
                    <label htmlFor={`slide-duration-${slide.key}`}>مدت (ثانیه)</label>
                    <input id={`slide-duration-${slide.key}`} value={slide.durationSeconds} onChange={(event) => patchSlide(slide.key, { durationSeconds: event.target.value })} inputMode="numeric" disabled={busy} />
                  </div>
                </div>
                <div className="field">
                  <label htmlFor={`slide-media-${slide.key}`}>نشانی رسانه</label>
                  <input id={`slide-media-${slide.key}`} value={slide.mediaUrl} onChange={(event) => patchSlide(slide.key, { mediaUrl: event.target.value })} dir="ltr" disabled={busy} />
                  <label className={styles.fileLabel}>
                    <Upload aria-hidden="true" />
                    {slide.kind === 'Video' ? 'بارگذاری ویدئو' : 'بارگذاری تصویر'}
                    <input
                      type="file"
                      accept={slide.kind === 'Video' ? 'video/mp4,video/webm' : 'image/*'}
                      className="visually-hidden"
                      onChange={(event) => void uploadTo(event.target.files?.[0], slide.key, slide.kind)}
                      disabled={busy || uploadBusy}
                    />
                  </label>
                  {slide.mediaUrl ? (slide.kind === 'Video'
                    ? <video className={styles.mediaPreview} src={mediaUrl(slide.mediaUrl)} controls preload="metadata" />
                    : <img className={styles.mediaPreview} src={mediaUrl(slide.mediaUrl)} alt={slide.caption || 'Slide image preview'} loading="lazy" />) : null}
                </div>
                <div className="field">
                  <label htmlFor={`slide-caption-${slide.key}`}>متن روی فریم</label>
                  <input id={`slide-caption-${slide.key}`} value={slide.caption} onChange={(event) => patchSlide(slide.key, { caption: event.target.value })} disabled={busy} />
                </div>
              </div>
            ))}
            <button type="button" className="button button-secondary" onClick={() => setDraft((current) => ({ ...current, slides: [...current.slides, newSlide()] }))} disabled={busy || draft.slides.length >= 30}>
              <Plus aria-hidden="true" />
              فریم تازه
            </button>
          </fieldset>

          <fieldset className={styles.fieldset}>
            <legend>محصولات پیشنهادی</legend>
            <div className={styles.productRow}>
              <input
                value={productTerm}
                onChange={(event) => setProductTerm(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key !== 'Enter') return;
                  event.preventDefault();
                  void loadProducts(productTerm.trim());
                }}
                placeholder="جست‌وجوی کالا"
                aria-label="جست‌وجوی کالا برای استوری"
                disabled={busy}
              />
              <button type="button" className="button button-secondary" onClick={() => void loadProducts(productTerm.trim())} disabled={busy}>
                جست‌وجو
              </button>
            </div>
            <div className={styles.productRow}>
              <select value={productChoice} onChange={(event) => setProductChoice(event.target.value)} aria-label="انتخاب کالا برای استوری" disabled={busy}>
                {products.length === 0 && <option value="">کالایی پیدا نشد</option>}
                {products.map((product) => <option key={product.id} value={product.id}>{product.name}</option>)}
              </select>
              <button type="button" className="button button-secondary" onClick={addProduct} disabled={busy || !productChoice}>
                <Plus aria-hidden="true" />
                افزودن
              </button>
            </div>
            {draft.productIds.length === 0 ? (
              <p className={styles.note}>برای انتشار استوری، دست‌کم یک محصول پیشنهاد دهید.</p>
            ) : (
              <ul className={styles.chips}>
                {draft.productIds.map((id) => (
                  <li key={id}>
                    <span>{productName(id)}</span>
                    <button type="button" onClick={() => setDraft((current) => ({ ...current, productIds: current.productIds.filter((item) => item !== id) }))} disabled={busy} aria-label={`حذف ${productName(id)}`}>
                      <Trash2 aria-hidden="true" />
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </fieldset>

          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ استوری
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
