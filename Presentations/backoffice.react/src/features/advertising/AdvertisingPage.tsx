import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import {
  Archive, LoaderCircle, Megaphone, Pause, Pencil, Play, Plus, RefreshCw, Settings2, Upload
} from 'lucide-react';
import { listCampaigns } from '../../api/resources/advertising/actions/listCampaigns';
import { createCampaign } from '../../api/resources/advertising/actions/createCampaign';
import { updateCampaign } from '../../api/resources/advertising/actions/updateCampaign';
import { changeCampaignStatus, type CampaignCommand } from '../../api/resources/advertising/actions/changeCampaignStatus';
import { getAdvertisingPolicy } from '../../api/resources/advertising/actions/getAdvertisingPolicy';
import { updateAdvertisingPolicy } from '../../api/resources/advertising/actions/updateAdvertisingPolicy';
import type { AdvertisingPolicyItem, CampaignInput, CampaignItem } from '../../api/resources/advertising/types';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import type { CatalogProductListItem } from '../../api/resources/catalog/types';
import { listPages } from '../../api/resources/content/actions/listPages';
import type { ContentPageItem } from '../../api/resources/content/types';
import { uploadImage } from '../../api/resources/uploads/actions/uploadImage';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { SidePanel } from '../../components/ui/SidePanel';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDate, formatNumber, parseNumericInput } from '../../lib/format';
import { mediaUrl } from '../../lib/mediaUrl';
import { isHttpUrl } from '../../lib/validation';
import {
  campaignStatusLabel,
  fromLocalDateTimeInput,
  placementLabel,
  placementOptions,
  toLocalDateTimeInput
} from './advertisingLabels';
import styles from './AdvertisingPage.module.css';

type TabId = 'campaigns' | 'policy';

interface CampaignDraft {
  name: string;
  title: string;
  description: string;
  imageUrl: string;
  targetUrl: string;
  placement: number;
  productId: string;
  contentPageId: string;
  startAt: string;
  endAt: string;
  priority: string;
  maxImpressions: string;
  maxClicks: string;
}

const dayMs = 24 * 60 * 60 * 1000;

function emptyDraft(durationDays = 30): CampaignDraft {
  const start = new Date();
  start.setMinutes(0, 0, 0);
  return {
    name: '',
    title: '',
    description: '',
    imageUrl: '',
    targetUrl: '',
    placement: 1,
    productId: '',
    contentPageId: '',
    startAt: toLocalDateTimeInput(start),
    endAt: toLocalDateTimeInput(new Date(start.getTime() + durationDays * dayMs)),
    priority: '0',
    maxImpressions: '0',
    maxClicks: '0'
  };
}

function draftFrom(campaign: CampaignItem): CampaignDraft {
  return {
    name: campaign.name,
    title: campaign.title,
    description: campaign.description ?? '',
    imageUrl: campaign.imageUrl ?? '',
    targetUrl: campaign.targetUrl,
    placement: campaign.placement,
    productId: campaign.productId ?? '',
    contentPageId: campaign.contentPageId ?? '',
    startAt: toLocalDateTimeInput(campaign.startAt),
    endAt: toLocalDateTimeInput(campaign.endAt),
    priority: String(campaign.priority),
    maxImpressions: String(campaign.maxImpressions),
    maxClicks: String(campaign.maxClicks)
  };
}

export function AdvertisingPage() {
  const { notify } = useToast();
  const [tab, setTab] = useState<TabId>('campaigns');
  const [campaigns, setCampaigns] = useState<CampaignItem[]>([]);
  const [policy, setPolicy] = useState<AdvertisingPolicyItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);

  const [editing, setEditing] = useState<CampaignItem | null>(null);
  const [creating, setCreating] = useState(false);
  const [draft, setDraft] = useState<CampaignDraft>(emptyDraft);
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [uploadBusy, setUploadBusy] = useState(false);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const [products, setProducts] = useState<CatalogProductListItem[]>([]);
  const [pages, setPages] = useState<ContentPageItem[]>([]);
  const busyRef = useRef(false);
  const rowBusyRef = useRef(false);

  const [policyDraft, setPolicyDraft] = useState<AdvertisingPolicyItem | null>(null);
  const [policyError, setPolicyError] = useState<string | null>(null);
  const [policyBusy, setPolicyBusy] = useState(false);
  const policyBusyRef = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([listCampaigns(controller.signal), getAdvertisingPolicy(controller.signal)])
      .then(([campaignRows, policyRow]) => {
        setCampaigns(campaignRows);
        setPolicy(policyRow);
        setPolicyDraft(policyRow);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری تبلیغات انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const openCreate = () => {
    setEditing(null);
    setCreating(true);
    setDraft(emptyDraft(policy?.defaultDurationDays ?? 30));
    setFormError(null);
    void loadTargets();
  };

  const openEdit = (campaign: CampaignItem) => {
    setEditing(campaign);
    setCreating(false);
    setDraft(draftFrom(campaign));
    setFormError(null);
    void loadTargets();
  };

  const close = () => {
    setEditing(null);
    setCreating(false);
    setFormError(null);
  };

  const loadTargets = async () => {
    const [productResult, pageResult] = await Promise.allSettled([
      listProducts({ pageSize: 50 }),
      listPages()
    ]);
    if (productResult.status === 'fulfilled') setProducts(productResult.value.items);
    if (pageResult.status === 'fulfilled') setPages(pageResult.value);
  };

  const patch = (value: Partial<CampaignDraft>) => setDraft((current) => ({ ...current, ...value }));

  const uploadCreative = async (file: File | undefined) => {
    if (!file) return;
    setUploadBusy(true);
    setFormError(null);
    try {
      const uploaded = await uploadImage(file);
      patch({ imageUrl: uploaded.url });
      notify('تصویر کمپین بارگذاری شد.', 'success');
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

    const name = draft.name.trim();
    const title = draft.title.trim();
    if (name.length < 2 || name.length > 120) { setFormError('نام کمپین باید بین ۲ تا ۱۲۰ کاراکتر باشد.'); return; }
    if (title.length < 2 || title.length > 200) { setFormError('عنوان کمپین باید بین ۲ تا ۲۰۰ کاراکتر باشد.'); return; }
    if (!isHttpUrl(draft.targetUrl)) { setFormError('نشانی مقصد باید با http یا https شروع شود.'); return; }
    const startAt = fromLocalDateTimeInput(draft.startAt);
    const endAt = fromLocalDateTimeInput(draft.endAt);
    if (!startAt || !endAt) { setFormError('تاریخ شروع و پایان را کامل کنید.'); return; }
    if (new Date(endAt) <= new Date(startAt)) { setFormError('تاریخ پایان باید بعد از تاریخ شروع باشد.'); return; }
    if (draft.placement === 2 && !draft.productId) { setFormError('برای کمپین محصول، یک محصول انتخاب کنید.'); return; }
    if (draft.placement === 3 && !draft.contentPageId) { setFormError('برای کمپین صفحهٔ محتوا، یک صفحه انتخاب کنید.'); return; }

    const payload: CampaignInput = {
      name,
      title,
      description: draft.description.trim() || null,
      imageUrl: draft.imageUrl.trim() || null,
      targetUrl: draft.targetUrl.trim(),
      placement: draft.placement,
      productId: draft.placement === 2 ? draft.productId : null,
      contentPageId: draft.placement === 3 ? draft.contentPageId : null,
      startAt,
      endAt,
      priority: parseNumericInput(draft.priority) ?? 0,
      maxImpressions: parseNumericInput(draft.maxImpressions) ?? 0,
      maxClicks: parseNumericInput(draft.maxClicks) ?? 0
    };

    busyRef.current = true;
    setBusy(true);
    try {
      if (editing) {
        await updateCampaign(editing.id, payload);
        notify(`کمپین «${payload.name}» ذخیره شد.`, 'success');
      } else {
        await createCampaign(payload);
        notify(`کمپین «${payload.name}» ساخته شد.`, 'success');
      }
      close();
      refresh();
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ کمپین انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  const runCommand = async (campaign: CampaignItem, command: CampaignCommand) => {
    if (rowBusyRef.current) return;
    const labels: Record<CampaignCommand, string> = { activate: 'فعال‌سازی', pause: 'توقف', archive: 'بایگانی' };
    if (!window.confirm(`${labels[command]} کمپین «${campaign.name}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(campaign.id);
    try {
      const updated = await changeCampaignStatus(campaign.id, command);
      setCampaigns((rows) => rows.map((row) => (row.id === updated.id ? updated : row)));
      notify(`کمپین «${campaign.name}» ${labels[command]} شد.`, 'success');
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت کمپین انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const savePolicy = async (event: FormEvent) => {
    event.preventDefault();
    if (policyBusyRef.current || !policyDraft) return;
    setPolicyError(null);
    if (policyDraft.maxAdsPerPlacement < 1 || policyDraft.maxAdsPerPlacement > 50) {
      setPolicyError('حداکثر تبلیغ در هر جایگاه باید بین ۱ تا ۵۰ باشد.');
      return;
    }
    if (policyDraft.defaultDurationDays < 1 || policyDraft.defaultDurationDays > 3650) {
      setPolicyError('مدت پیش‌فرض باید بین ۱ تا ۳۶۵۰ روز باشد.');
      return;
    }
    if (policyDraft.frequencyCapHours < 0 || policyDraft.frequencyCapHours > 8760) {
      setPolicyError('سقف نمایش به کاربر باید بین ۰ تا ۸۷۶۰ ساعت باشد.');
      return;
    }

    policyBusyRef.current = true;
    setPolicyBusy(true);
    try {
      const saved = await updateAdvertisingPolicy(policyDraft);
      setPolicy(saved);
      setPolicyDraft(saved);
      notify('سیاست نمایش تبلیغ ذخیره شد.', 'success');
    } catch (cause) {
      setPolicyError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ سیاست تبلیغ انجام نشد.');
    } finally {
      policyBusyRef.current = false;
      setPolicyBusy(false);
    }
  };

  const patchPolicy = (value: Partial<AdvertisingPolicyItem>) =>
    setPolicyDraft((current) => (current ? { ...current, ...value } : current));

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>تبلیغات</h1>
          <p>کمپین‌های جایگاه‌دار و سیاست نمایش؛ فقط کمپین فعال و در بازهٔ زمانی در فروشگاه دیده می‌شود.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های تبلیغات">
        {([
          { id: 'campaigns' as const, label: 'کمپین‌ها', icon: Megaphone },
          { id: 'policy' as const, label: 'سیاست نمایش', icon: Settings2 }
        ]).map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`advertising-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="advertising-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => setTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
            </button>
          );
        })}
      </div>

      <div id="advertising-panel" role="tabpanel" aria-labelledby={`advertising-tab-${tab}`}>
        {loading ? (
          <PageLoading label="در حال بارگذاری تبلیغات…" />
        ) : error ? (
          <PageError message={error} onRetry={refresh} />
        ) : tab === 'campaigns' ? (
          <div className={styles.stack}>
            <div className={styles.toolbar}>
              <button type="button" className="button" onClick={openCreate}>
                <Plus aria-hidden="true" />
                کمپین تازه
              </button>
            </div>
            {campaigns.length === 0 ? (
              <EmptyState title="کمپینی ثبت نشده است">نخستین کمپین را برای جایگاه مورد نظر بسازید.</EmptyState>
            ) : (
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>نام</th>
                      <th>جایگاه</th>
                      <th>بازه</th>
                      <th>نمایش / کلیک</th>
                      <th>وضعیت</th>
                      <th><span className="visually-hidden">عملیات</span></th>
                    </tr>
                  </thead>
                  <tbody>
                    {campaigns.map((campaign) => (
                      <tr key={campaign.id}>
                        <td data-label="نام">
                          <strong>{campaign.name}</strong>
                          <span className={styles.subtle}>{campaign.title}</span>
                        </td>
                        <td data-label="جایگاه">{placementLabel(campaign.placement)}</td>
                        <td data-label="بازه">
                          {formatDate(campaign.startAt)} تا {formatDate(campaign.endAt)}
                        </td>
                        <td data-label="نمایش / کلیک">
                          {formatNumber(campaign.impressions)} / {formatNumber(campaign.clicks)}
                        </td>
                        <td data-label="وضعیت">
                          <span className={`${styles.badge} ${styles[`status${campaign.status}`] ?? ''}`}>
                            {campaignStatusLabel(campaign.status)}
                          </span>
                        </td>
                        <td data-label="عملیات">
                          <div className={styles.rowActions}>
                            <button type="button" className="button button-secondary button-icon" onClick={() => openEdit(campaign)} aria-label={`ویرایش ${campaign.name}`} title="ویرایش">
                              <Pencil aria-hidden="true" />
                            </button>
                            {campaign.status !== 2 && campaign.status !== 4 && (
                              <button type="button" className="button button-secondary button-icon" onClick={() => void runCommand(campaign, 'activate')} disabled={rowBusy === campaign.id} aria-label={`فعال‌سازی ${campaign.name}`} title="فعال‌سازی">
                                {rowBusy === campaign.id ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Play aria-hidden="true" />}
                              </button>
                            )}
                            {campaign.status === 2 && (
                              <button type="button" className="button button-secondary button-icon" onClick={() => void runCommand(campaign, 'pause')} disabled={rowBusy === campaign.id} aria-label={`توقف ${campaign.name}`} title="توقف">
                                <Pause aria-hidden="true" />
                              </button>
                            )}
                            {campaign.status !== 4 && (
                              <button type="button" className="button button-secondary button-icon" onClick={() => void runCommand(campaign, 'archive')} disabled={rowBusy === campaign.id} aria-label={`بایگانی ${campaign.name}`} title="بایگانی">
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
          </div>
        ) : policyDraft ? (
          <form className={styles.card} onSubmit={savePolicy} aria-label="سیاست نمایش تبلیغ" noValidate>
            <h2 className={styles.cardTitle}>سیاست نمایش</h2>
            <label className={styles.checkbox}>
              <input type="checkbox" checked={policyDraft.enabled} onChange={(event) => patchPolicy({ enabled: event.target.checked })} disabled={policyBusy} />
              تبلیغات در فروشگاه فعال باشد
            </label>
            <label className={styles.checkbox}>
              <input type="checkbox" checked={policyDraft.requireDisclosure} onChange={(event) => patchPolicy({ requireDisclosure: event.target.checked })} disabled={policyBusy} />
              برچسب «تبلیغ» روی کمپین‌ها نمایش داده شود
            </label>
            <div className={styles.formGrid}>
              <div className="field">
                <label htmlFor="policy-max">حداکثر تبلیغ در هر جایگاه</label>
                <input id="policy-max" inputMode="numeric" value={policyDraft.maxAdsPerPlacement} onChange={(event) => patchPolicy({ maxAdsPerPlacement: Number(event.target.value) || 0 })} disabled={policyBusy} />
              </div>
              <div className="field">
                <label htmlFor="policy-days">مدت پیش‌فرض (روز)</label>
                <input id="policy-days" inputMode="numeric" value={policyDraft.defaultDurationDays} onChange={(event) => patchPolicy({ defaultDurationDays: Number(event.target.value) || 0 })} disabled={policyBusy} />
              </div>
              <div className="field">
                <label htmlFor="policy-cap">سقف نمایش به هر کاربر (ساعت)</label>
                <input id="policy-cap" inputMode="numeric" value={policyDraft.frequencyCapHours} onChange={(event) => patchPolicy({ frequencyCapHours: Number(event.target.value) || 0 })} disabled={policyBusy} />
              </div>
            </div>
            {policyError && <p className={styles.error} role="alert">{policyError}</p>}
            <div className={styles.formActions}>
              <button type="submit" className="button" disabled={policyBusy}>
                {policyBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
                ذخیرهٔ سیاست
              </button>
            </div>
          </form>
        ) : (
          <EmptyState title="سیاست نمایش بارگذاری نشد">دوباره تلاش کنید.</EmptyState>
        )}
      </div>

      <SidePanel
        open={creating || editing !== null}
        title={editing ? 'ویرایش کمپین' : 'کمپین تازه'}
        description="کمپین تازه در وضعیت پیش‌نویس ساخته می‌شود؛ برای نمایش، آن را فعال کنید."
        busy={busy}
        onClose={close}
      >
        <form className={styles.form} onSubmit={submit} aria-label="فرم کمپین" noValidate>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="campaign-name">نام کمپین</label>
              <input id="campaign-name" value={draft.name} onChange={(event) => patch({ name: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="campaign-placement">جایگاه</label>
              <select
                id="campaign-placement"
                value={draft.placement}
                onChange={(event) => patch({ placement: Number(event.target.value), productId: '', contentPageId: '' })}
                disabled={busy}
              >
                {placementOptions.map((option) => (
                  <option key={option.value} value={option.value}>{option.label}</option>
                ))}
              </select>
            </div>
          </div>
          <div className="field">
            <label htmlFor="campaign-title">عنوان نمایشی</label>
            <input id="campaign-title" value={draft.title} onChange={(event) => patch({ title: event.target.value })} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="campaign-description">توضیح</label>
            <textarea id="campaign-description" rows={2} value={draft.description} onChange={(event) => patch({ description: event.target.value })} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="campaign-target">نشانی مقصد (http/https)</label>
            <input id="campaign-target" value={draft.targetUrl} onChange={(event) => patch({ targetUrl: event.target.value })} dir="ltr" disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="campaign-image">تصویر کمپین</label>
            <input id="campaign-image" value={draft.imageUrl} onChange={(event) => patch({ imageUrl: event.target.value })} dir="ltr" disabled={busy} />
            <label className={styles.fileLabel}>
              <Upload aria-hidden="true" />
              بارگذاری تصویر
              <input type="file" accept="image/*" className="visually-hidden" onChange={(event) => void uploadCreative(event.target.files?.[0])} disabled={busy || uploadBusy} />
            </label>
            {draft.imageUrl ? <img className={styles.mediaPreview} src={mediaUrl(draft.imageUrl)} alt="Campaign image preview" /> : null}
          </div>

          {draft.placement === 2 && (
            <div className="field">
              <label htmlFor="campaign-product">محصول هدف</label>
              <select id="campaign-product" value={draft.productId} onChange={(event) => patch({ productId: event.target.value })} disabled={busy}>
                <option value="">انتخاب محصول…</option>
                {products.map((product) => <option key={product.id} value={product.id}>{product.name}</option>)}
              </select>
            </div>
          )}
          {draft.placement === 3 && (
            <div className="field">
              <label htmlFor="campaign-page">صفحهٔ محتوای هدف</label>
              <select id="campaign-page" value={draft.contentPageId} onChange={(event) => patch({ contentPageId: event.target.value })} disabled={busy}>
                <option value="">انتخاب صفحه…</option>
                {pages.map((page) => <option key={page.id} value={page.id}>{page.title}</option>)}
              </select>
            </div>
          )}

          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="campaign-start">شروع</label>
              <input id="campaign-start" type="datetime-local" value={draft.startAt} onChange={(event) => patch({ startAt: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="campaign-end">پایان</label>
              <input id="campaign-end" type="datetime-local" value={draft.endAt} onChange={(event) => patch({ endAt: event.target.value })} disabled={busy} />
            </div>
          </div>
          <div className={styles.formGrid}>
            <div className="field">
              <label htmlFor="campaign-priority">اولویت</label>
              <input id="campaign-priority" inputMode="numeric" value={draft.priority} onChange={(event) => patch({ priority: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="campaign-max-impressions">سقف نمایش (۰ = بی‌نهایت)</label>
              <input id="campaign-max-impressions" inputMode="numeric" value={draft.maxImpressions} onChange={(event) => patch({ maxImpressions: event.target.value })} disabled={busy} />
            </div>
            <div className="field">
              <label htmlFor="campaign-max-clicks">سقف کلیک (۰ = بی‌نهایت)</label>
              <input id="campaign-max-clicks" inputMode="numeric" value={draft.maxClicks} onChange={(event) => patch({ maxClicks: event.target.value })} disabled={busy} />
            </div>
          </div>

          {formError && <p className={styles.error} role="alert">{formError}</p>}
          <div className={styles.formActions}>
            <button type="button" className="button button-secondary" onClick={close} disabled={busy}>انصراف</button>
            <button type="submit" className="button" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ کمپین
            </button>
          </div>
        </form>
      </SidePanel>
    </div>
  );
}
