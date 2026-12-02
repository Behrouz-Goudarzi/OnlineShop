import { useEffect, useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, RefreshCw, Save, ShieldAlert } from 'lucide-react';
import { getAdminSiteSettings } from '../../api/resources/siteSettings/actions/getAdminSiteSettings';
import { updateSiteSettings } from '../../api/resources/siteSettings/actions/updateSiteSettings';
import type { SiteSettingsInput, SiteSettingsItem } from '../../api/resources/siteSettings/types';
import { PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { useAuth } from '../../auth/AuthProvider';
import { Roles } from '../../auth/permissions';
import { isHttpUrl } from '../../lib/validation';
import styles from './SettingsPage.module.css';

type FieldKey = Exclude<keyof SiteSettingsInput, 'maintenanceMode' | 'trustBadgeEnabled'>;
type Draft = Record<FieldKey, string> & { maintenanceMode: boolean; trustBadgeEnabled: boolean };

function toDraft(settings: SiteSettingsItem): Draft {
  return {
    siteName: settings.siteName,
    siteDescription: settings.siteDescription,
    logoUrl: settings.logoUrl ?? '',
    faviconUrl: settings.faviconUrl ?? '',
    defaultTitle: settings.defaultTitle ?? '',
    defaultMetaDescription: settings.defaultMetaDescription ?? '',
    defaultKeywords: settings.defaultKeywords ?? '',
    canonicalBaseUrl: settings.canonicalBaseUrl ?? '',
    openGraphImageUrl: settings.openGraphImageUrl ?? '',
    twitterHandle: settings.twitterHandle ?? '',
    instagramUrl: settings.instagramUrl ?? '',
    telegramUrl: settings.telegramUrl ?? '',
    supportPhone: settings.supportPhone ?? '',
    supportEmail: settings.supportEmail ?? '',
    address: settings.address ?? '',
    headScripts: settings.headScripts ?? '',
    bodyStartScripts: settings.bodyStartScripts ?? '',
    bodyEndScripts: settings.bodyEndScripts ?? '',
    maintenanceMode: settings.maintenanceMode,
    maintenanceMessage: settings.maintenanceMessage ?? '',
    aboutTitle: settings.aboutTitle ?? '',
    aboutSubtitle: settings.aboutSubtitle ?? '',
    aboutHeroImageUrl: settings.aboutHeroImageUrl ?? '',
    aboutBody: settings.aboutBody ?? '',
    aboutHighlights: settings.aboutHighlights ?? '',
    contactPageTitle: settings.contactPageTitle ?? '',
    contactPageContent: settings.contactPageContent ?? '',
    rulesPageTitle: settings.rulesPageTitle ?? '',
    rulesPageContent: settings.rulesPageContent ?? '',
    heroEyebrow: settings.heroEyebrow ?? '',
    heroTitle: settings.heroTitle ?? '',
    heroSubtitle: settings.heroSubtitle ?? '',
    heroImageUrl: settings.heroImageUrl ?? '',
    trustBadgeEnabled: settings.trustBadgeEnabled,
    trustBadgeScriptUrl: settings.trustBadgeScriptUrl ?? ''
  };
}

function toPayload(draft: Draft): SiteSettingsInput {
  const text = (value: string) => (value.trim() ? value.trim() : null);
  return {
    siteName: draft.siteName.trim(),
    siteDescription: draft.siteDescription.trim(),
    logoUrl: text(draft.logoUrl),
    faviconUrl: text(draft.faviconUrl),
    defaultTitle: text(draft.defaultTitle),
    defaultMetaDescription: text(draft.defaultMetaDescription),
    defaultKeywords: text(draft.defaultKeywords),
    canonicalBaseUrl: text(draft.canonicalBaseUrl),
    openGraphImageUrl: text(draft.openGraphImageUrl),
    twitterHandle: text(draft.twitterHandle),
    instagramUrl: text(draft.instagramUrl),
    telegramUrl: text(draft.telegramUrl),
    supportPhone: text(draft.supportPhone),
    supportEmail: text(draft.supportEmail),
    address: text(draft.address),
    headScripts: text(draft.headScripts),
    bodyStartScripts: text(draft.bodyStartScripts),
    bodyEndScripts: text(draft.bodyEndScripts),
    maintenanceMode: draft.maintenanceMode,
    maintenanceMessage: text(draft.maintenanceMessage),
    aboutTitle: text(draft.aboutTitle),
    aboutSubtitle: text(draft.aboutSubtitle),
    aboutHeroImageUrl: text(draft.aboutHeroImageUrl),
    aboutBody: text(draft.aboutBody),
    aboutHighlights: text(draft.aboutHighlights),
    contactPageTitle: text(draft.contactPageTitle),
    contactPageContent: text(draft.contactPageContent),
    rulesPageTitle: text(draft.rulesPageTitle),
    rulesPageContent: text(draft.rulesPageContent),
    heroEyebrow: text(draft.heroEyebrow),
    heroTitle: text(draft.heroTitle),
    heroSubtitle: text(draft.heroSubtitle),
    heroImageUrl: text(draft.heroImageUrl),
    trustBadgeEnabled: draft.trustBadgeEnabled,
    trustBadgeScriptUrl: text(draft.trustBadgeScriptUrl)
  };
}

function isHttpsUrl(value: string): boolean {
  try {
    const url = new URL(value.trim());
    return url.protocol === 'https:' && Boolean(url.hostname);
  } catch {
    return false;
  }
}

const urlFields: FieldKey[] = [
  'logoUrl', 'faviconUrl', 'canonicalBaseUrl', 'openGraphImageUrl',
  'instagramUrl', 'telegramUrl', 'aboutHeroImageUrl', 'heroImageUrl'
];

export function SettingsPage() {
  const { notify } = useToast();
  const { user } = useAuth();
  const canEdit = user?.roles?.some((role) => role.toLowerCase() === Roles.admin.toLowerCase()) ?? false;

  const [draft, setDraft] = useState<Draft | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const busyRef = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    getAdminSiteSettings(controller.signal)
      .then((settings) => setDraft(toDraft(settings)))
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری تنظیمات انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey]);

  const refresh = () => setRefreshKey((key) => key + 1);
  const patch = (value: Partial<Draft>) => setDraft((current) => (current ? { ...current, ...value } : current));

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current || !draft) return;
    setFormError(null);
    if (!draft.siteName.trim()) { setFormError('نام سایت الزامی است.'); return; }
    const broken = urlFields.find((key) => draft[key].trim() && !isHttpUrl(draft[key]));
    if (broken) { setFormError('نشانی‌های سایت باید با http یا https شروع شوند.'); return; }
    const trustUrl = draft.trustBadgeScriptUrl.trim();
    if (trustUrl && !isHttpsUrl(trustUrl)) { setFormError('نشانی اسکریپت نماد اعتماد باید یک آدرس کامل https باشد.'); return; }
    if (draft.trustBadgeEnabled && !isHttpsUrl(trustUrl)) { setFormError('برای فعال‌کردن نماد اعتماد، نشانی اسکریپت https معتبر الزامی است.'); return; }

    busyRef.current = true;
    setBusy(true);
    try {
      const saved = await updateSiteSettings(toPayload(draft));
      setDraft(toDraft(saved));
      notify('تنظیمات سایت ذخیره شد.', 'success');
    } catch (cause) {
      setFormError(cause instanceof Error && cause.message ? cause.message : 'ذخیرهٔ تنظیمات انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  if (loading) return <div className="page"><PageLoading label="در حال بارگذاری تنظیمات…" /></div>;
  if (error) return <div className="page"><PageError message={error} onRetry={refresh} /></div>;
  if (!draft) return <div className="page"><PageError message="تنظیمات در دسترس نیست." onRetry={refresh} /></div>;

  const disabled = busy || !canEdit;
  const field = (key: FieldKey, label: string, options: { dir?: 'ltr'; rows?: number; hint?: string } = {}) => (
    <div className="field">
      <label htmlFor={`setting-${key}`}>{label}</label>
      {options.rows ? (
        <textarea
          id={`setting-${key}`}
          rows={options.rows}
          value={draft[key]}
          onChange={(event) => patch({ [key]: event.target.value } as Partial<Draft>)}
          dir={options.dir}
          disabled={disabled}
        />
      ) : (
        <input
          id={`setting-${key}`}
          value={draft[key]}
          onChange={(event) => patch({ [key]: event.target.value } as Partial<Draft>)}
          dir={options.dir}
          disabled={disabled}
        />
      )}
      {options.hint && <span className={styles.hint}>{options.hint}</span>}
    </div>
  );

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>تنظیمات سایت</h1>
          <p>هویت فروشگاه، سئو، شبکه‌های اجتماعی، اسکریپت‌ها، حالت تعمیرات و متن صفحه‌های ثابت.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      {!canEdit && (
        <p className={styles.notice} role="status">
          <ShieldAlert aria-hidden="true" />
          ذخیرهٔ تنظیمات فقط برای نقش مدیر (Admin) مجاز است؛ این فرم برای شما فقط خواندنی است.
        </p>
      )}

      <form className={styles.form} onSubmit={submit} noValidate>
        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>هویت و تماس</h2>
          <div className={styles.grid}>
            {field('siteName', 'نام سایت')}
            {field('supportPhone', 'تلفن پشتیبانی', { dir: 'ltr' })}
            {field('supportEmail', 'ایمیل پشتیبانی', { dir: 'ltr' })}
            {field('address', 'نشانی')}
            {field('logoUrl', 'نشانی لوگو', { dir: 'ltr' })}
            {field('faviconUrl', 'نشانی فاوآیکون', { dir: 'ltr' })}
          </div>
          {field('siteDescription', 'توضیح کوتاه سایت', { rows: 2 })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>سئو و اشتراک‌گذاری</h2>
          <div className={styles.grid}>
            {field('defaultTitle', 'عنوان پیش‌فرض')}
            {field('defaultKeywords', 'کلیدواژه‌ها')}
            {field('canonicalBaseUrl', 'نشانی پایه (canonical)', { dir: 'ltr' })}
            {field('openGraphImageUrl', 'تصویر اشتراک‌گذاری', { dir: 'ltr' })}
          </div>
          {field('defaultMetaDescription', 'توضیح متای پیش‌فرض', { rows: 2 })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>شبکه‌های اجتماعی</h2>
          <div className={styles.grid}>
            {field('twitterHandle', 'شناسه توییتر (X)', { dir: 'ltr' })}
            {field('instagramUrl', 'نشانی اینستاگرام', { dir: 'ltr' })}
            {field('telegramUrl', 'نشانی تلگرام', { dir: 'ltr' })}
          </div>
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>اسکریپت‌ها</h2>
          <p className={styles.notice}>
            <ShieldAlert aria-hidden="true" />
            این متن‌ها فقط به‌عنوان متن ذخیره می‌شوند و در پنل اجرا یا رندر نمی‌شوند. فقط کدهای مورد اعتماد را وارد کنید.
          </p>
          {field('headScripts', 'اسکریپت head', { dir: 'ltr', rows: 4 })}
          {field('bodyStartScripts', 'اسکریپت ابتدای body', { dir: 'ltr', rows: 4 })}
          {field('bodyEndScripts', 'اسکریپت انتهای body', { dir: 'ltr', rows: 4 })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>حالت تعمیرات</h2>
          <label className={styles.checkbox}>
            <input
              type="checkbox"
              checked={draft.maintenanceMode}
              onChange={(event) => patch({ maintenanceMode: event.target.checked })}
              disabled={disabled}
            />
            فروشگاه در حالت تعمیرات باشد
          </label>
          {field('maintenanceMessage', 'پیام تعمیرات', { rows: 2 })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>هیرو فروشگاه</h2>
          <div className={styles.grid}>
            {field('heroEyebrow', 'متن کوتاه بالای عنوان')}
            {field('heroTitle', 'عنوان هیرو')}
            {field('heroImageUrl', 'نشانی تصویر هیرو', { dir: 'ltr', hint: 'اختیاری؛ فقط نشانی کامل http یا https پذیرفته می‌شود.' })}
          </div>
          {field('heroSubtitle', 'زیرعنوان هیرو', { rows: 2 })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>نماد اعتماد</h2>
          <label className={styles.checkbox}>
            <input type="checkbox" checked={draft.trustBadgeEnabled}
              onChange={(event) => patch({ trustBadgeEnabled: event.target.checked })} disabled={disabled} />
            نمایش نماد اعتماد در فروشگاه
          </label>
          {field('trustBadgeScriptUrl', 'نشانی اسکریپت نماد اعتماد', { dir: 'ltr', hint: 'نشانی کامل https؛ منبع باید در CSP سایت مجاز شده باشد.' })}
        </section>

        <section className={styles.section}>
          <h2 className={styles.sectionTitle}>صفحه‌های ثابت</h2>
          <div className={styles.grid}>
            {field('aboutTitle', 'عنوان درباره ما')}
            {field('aboutSubtitle', 'زیرعنوان درباره ما')}
            {field('aboutHeroImageUrl', 'تصویر سرصفحه درباره ما', { dir: 'ltr' })}
            {field('contactPageTitle', 'عنوان صفحه تماس')}
            {field('rulesPageTitle', 'عنوان صفحه قوانین')}
          </div>
          {field('aboutBody', 'متن درباره ما', { rows: 5 })}
          {field('aboutHighlights', 'نکته‌های برجسته درباره ما', { rows: 3 })}
          {field('contactPageContent', 'متن صفحه تماس', { rows: 4 })}
          {field('rulesPageContent', 'متن صفحه قوانین', { rows: 4 })}
        </section>

        {formError && <p className={styles.error} role="alert">{formError}</p>}
        <div className={styles.actions}>
          <button type="submit" className="button" disabled={disabled}>
            {busy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <Save aria-hidden="true" />}
            ذخیرهٔ تنظیمات
          </button>
        </div>
      </form>
    </div>
  );
}
