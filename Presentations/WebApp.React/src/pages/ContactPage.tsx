import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { sendContactMessage } from '../api/resources/contact/actions/sendContactMessage';
import { getPlacement } from '../api/resources/content/actions/getPlacement';
import { RichBody } from '../components/content/RichBody';
import { Breadcrumbs } from '../components/ui/Breadcrumbs';
import { Button } from '../components/ui/Button';
import { Seo } from '../components/ui/Seo';
import { useAsync } from '../hooks/useAsync';
import { Icon } from '../icons/Icon';
import { absoluteUrl } from '../lib/site';
import { contentPath } from '../lib/publicPaths';
import { breadcrumbSchema } from '../lib/schema';
import { APP_NAME } from '../api/config';
import { useSite } from '../state/SiteProvider';

const crumbs = [
  { name: 'خانه', path: '/' },
  { name: 'ارتباط با ما', path: '/contact' }
];

interface FormState {
  name: string;
  phone: string;
  email: string;
  subject: string;
  text: string;
}

const empty: FormState = { name: '', phone: '', email: '', subject: '', text: '' };

/** The dedicated contact page: real channels from settings plus a message form. */
export function ContactPage() {
  const { settings } = useSite();
  const sections = useAsync((signal) => getPlacement('Contact', undefined, signal), []);
  const [form, setForm] = useState<FormState>(empty);
  const [errors, setErrors] = useState<Partial<Record<keyof FormState, string>>>({});
  const [sending, setSending] = useState(false);
  const [sent, setSent] = useState(false);
  const [failure, setFailure] = useState<string | null>(null);

  const title = settings?.contactPageTitle?.trim() || 'ارتباط با ما';
  const siteName = settings?.siteName || APP_NAME;
  const placed = (sections.data?.items ?? []).filter((page) => page.status === 2);

  const jsonLd = [
    {
      '@context': 'https://schema.org',
      '@type': 'ContactPage',
      name: title,
      url: absoluteUrl('/contact'),
      mainEntity: {
        '@type': 'Organization',
        name: siteName,
        ...(settings?.supportPhone || settings?.supportEmail
          ? {
              contactPoint: {
                '@type': 'ContactPoint',
                contactType: 'customer support',
                ...(settings?.supportPhone ? { telephone: settings.supportPhone } : {}),
                ...(settings?.supportEmail ? { email: settings.supportEmail } : {}),
                availableLanguage: 'fa'
              }
            }
          : {})
      }
    },
    breadcrumbSchema(crumbs)
  ];

  function update(field: keyof FormState, value: string) {
    setForm((current) => ({ ...current, [field]: value }));
    setErrors((current) => ({ ...current, [field]: undefined }));
  }

  function validate(): boolean {
    const next: Partial<Record<keyof FormState, string>> = {};
    if (form.name.trim().length < 2) next.name = 'نام را کامل بنویسید.';
    if (!form.phone.trim() && !form.email.trim()) next.phone = 'شمارهٔ تماس یا ایمیل لازم است.';
    if (form.email.trim() && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) next.email = 'ایمیل معتبر نیست.';
    if (form.text.trim().length < 10) next.text = 'متن پیام حداقل ۱۰ نویسه باشد.';
    setErrors(next);
    return Object.keys(next).length === 0;
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailure(null);
    if (!validate()) return;
    setSending(true);
    try {
      await sendContactMessage({
        name: form.name.trim(),
        phone: form.phone.trim() || undefined,
        email: form.email.trim() || undefined,
        subject: form.subject.trim() || undefined,
        text: form.text.trim()
      });
      setSent(true);
      setForm(empty);
    } catch (error) {
      setFailure(errorMessage(error));
    } finally {
      setSending(false);
    }
  }

  return (
    <>
      <Seo
        title={`${title} | ${siteName}`}
        description={`راه‌های ارتباط با ${siteName}: تلفن، ایمیل، شبکه‌های اجتماعی و فرم پیام.`}
        canonicalPath="/contact"
        jsonLd={jsonLd}
        keywords={[title, siteName, 'پشتیبانی', 'تماس با فروشگاه']}
      />

      <Breadcrumbs items={crumbs} />

      <header className="page-heading">
        <p className="eyebrow">پشتیبانی فروشگاه</p>
        <h1>{title}</h1>
        <Link className="button button-secondary" to="/support">پشتیبانی آنلاین</Link>
        <p className="answer-summary">
          برای پیگیری سفارش، پرسش دربارهٔ وزن و بسته‌بندی یا پیشنهاد همکاری با ما در تماس باشید؛ پیام‌ها در
          روزهای کاری بررسی می‌شوند.
        </p>
      </header>

      <div className="contact-layout">
        <section className="contact-channels" aria-labelledby="contact-channels-title">
          <h2 id="contact-channels-title">راه‌های ارتباطی</h2>
          <ul>
            {settings?.supportPhone ? (
              <li>
                <span aria-hidden="true"><Icon name="Phone" /></span>
                <div>
                  <strong>تلفن پشتیبانی</strong>
                  <a dir="ltr" href={`tel:${settings.supportPhone.replace(/\s+/g, '')}`}>{settings.supportPhone}</a>
                </div>
              </li>
            ) : null}
            {settings?.supportEmail ? (
              <li>
                <span aria-hidden="true"><Icon name="Mail" /></span>
                <div>
                  <strong>ایمیل</strong>
                  <a dir="ltr" href={`mailto:${settings.supportEmail}`}>{settings.supportEmail}</a>
                </div>
              </li>
            ) : null}
            {settings?.telegramUrl ? (
              <li>
                <span aria-hidden="true"><Icon name="MessageCircle" /></span>
                <div>
                  <strong>تلگرام</strong>
                  <a href={settings.telegramUrl} target="_blank" rel="noreferrer">گفت‌وگو در تلگرام</a>
                </div>
              </li>
            ) : null}
            {settings?.instagramUrl ? (
              <li>
                <span aria-hidden="true"><Icon name="Camera" /></span>
                <div>
                  <strong>اینستاگرام</strong>
                  <a href={settings.instagramUrl} target="_blank" rel="noreferrer">صفحهٔ فروشگاه</a>
                </div>
              </li>
            ) : null}
            {settings?.address ? (
              <li>
                <span aria-hidden="true"><Icon name="MapPin" /></span>
                <div>
                  <strong>نشانی</strong>
                  <span>{settings.address}</span>
                </div>
              </li>
            ) : null}
          </ul>
          {settings?.contactPageContent ? (
            <RichBody className="prose contact-note" body={settings.contactPageContent} />
          ) : null}
        </section>

        <section className="contact-form-card" aria-labelledby="contact-form-title">
          <h2 id="contact-form-title">پیام بفرستید</h2>
          {sent ? (
            <div className="contact-success" role="status">
              <span aria-hidden="true"><Icon name="Success" /></span>
              <p>پیام شما ثبت شد. در اولین فرصت کاری پاسخ می‌دهیم.</p>
              <Button variant="secondary" onClick={() => setSent(false)}>
                ارسال پیام دیگر
              </Button>
            </div>
          ) : (
            <form onSubmit={submit} noValidate>
              <div className="contact-field">
                <label htmlFor="contact-name">نام و نام خانوادگی</label>
                <input
                  id="contact-name"
                  value={form.name}
                  onChange={(event) => update('name', event.target.value)}
                  aria-invalid={Boolean(errors.name)}
                  aria-describedby={errors.name ? 'contact-name-error' : undefined}
                  autoComplete="name"
                />
                {errors.name ? <small id="contact-name-error" className="contact-field-error">{errors.name}</small> : null}
              </div>
              <div className="contact-form-row">
                <div className="contact-field">
                  <label htmlFor="contact-phone">شمارهٔ تماس</label>
                  <input
                    id="contact-phone"
                    dir="ltr"
                    inputMode="tel"
                    value={form.phone}
                    onChange={(event) => update('phone', event.target.value)}
                    aria-invalid={Boolean(errors.phone)}
                    aria-describedby={errors.phone ? 'contact-phone-error' : undefined}
                    autoComplete="tel"
                  />
                  {errors.phone ? <small id="contact-phone-error" className="contact-field-error">{errors.phone}</small> : null}
                </div>
                <div className="contact-field">
                  <label htmlFor="contact-email">ایمیل</label>
                  <input
                    id="contact-email"
                    dir="ltr"
                    type="email"
                    value={form.email}
                    onChange={(event) => update('email', event.target.value)}
                    aria-invalid={Boolean(errors.email)}
                    aria-describedby={errors.email ? 'contact-email-error' : undefined}
                    autoComplete="email"
                  />
                  {errors.email ? <small id="contact-email-error" className="contact-field-error">{errors.email}</small> : null}
                </div>
              </div>
              <div className="contact-field">
                <label htmlFor="contact-subject">موضوع</label>
                <input
                  id="contact-subject"
                  value={form.subject}
                  onChange={(event) => update('subject', event.target.value)}
                  placeholder="مثلاً پیگیری سفارش"
                />
              </div>
              <div className="contact-field">
                <label htmlFor="contact-text">متن پیام</label>
                <textarea
                  id="contact-text"
                  rows={5}
                  value={form.text}
                  onChange={(event) => update('text', event.target.value)}
                  aria-invalid={Boolean(errors.text)}
                  aria-describedby={errors.text ? 'contact-text-error' : undefined}
                />
                {errors.text ? <small id="contact-text-error" className="contact-field-error">{errors.text}</small> : null}
              </div>
              {failure ? <p className="inline-error" role="alert">{failure}</p> : null}
              <Button type="submit" block loading={sending}>
                ارسال پیام
              </Button>
              <p className="muted contact-form-hint">
                شمارهٔ تماس یا ایمیل را وارد کنید تا بتوانیم پاسخ دهیم. اطلاعات شما فقط برای پاسخ به همین پیام
                استفاده می‌شود.
              </p>
            </form>
          )}
        </section>
      </div>

      {placed.length > 0 ? (
        <section className="section" aria-labelledby="contact-more">
          <div className="section-heading">
            <h2 id="contact-more">پاسخ‌های آماده</h2>
            <Link className="text-link" to="/rules">قوانین خرید</Link>
          </div>
          <ul className="about-sections">
            {placed.map((page) => (
              <li key={page.id}>
                <Link to={contentPath(page.kind, page.slug)}>
                  <strong>{page.title}</strong>
                  {page.summary ? <p>{page.summary}</p> : null}
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}
    </>
  );
}

