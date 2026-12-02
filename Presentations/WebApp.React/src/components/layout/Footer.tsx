import { Link } from 'react-router-dom';
import { APP_NAME } from '../../api/config';
import { useLocation } from 'react-router-dom';
import type { PublicSiteSettings } from '../../api/types';
import { Icon } from '../../icons/Icon';
import { mediaUrl } from '../../lib/site';
import { TrustBadgeSlot } from '../shop/TrustBadgeSlot';

const year = new Intl.DateTimeFormat('fa-IR', { year: 'numeric' }).format(new Date());

/**
 * A floating footer card instead of a full-width link list: the brand promise, the
 * support channels as actions, and one clear next step.
 */
export function Footer({ settings }: { settings: PublicSiteSettings | null }) {
  const location = useLocation();
  const siteName = settings?.siteName || APP_NAME;

  return (
    <footer className="site-footer">
      <div className="glass footer-card">
        <div className="footer-brand">
          <span className="brand">
            {settings?.logoUrl ? (
              <img className="brand-logo" src={mediaUrl(settings.logoUrl)} alt="" width={32} height={32} loading="lazy" decoding="async" />
            ) : (
              <span className="brand-mark" aria-hidden="true"><Icon name="Wheat" /></span>
            )}
            <strong>{siteName}</strong>
          </span>
          <p>{settings?.siteDescription || 'حبوبات، خشکبار و ادویهٔ تازه با وزن دقیق و قیمت شفاف.'}</p>
          <ul className="footer-badges" aria-label="مزیت‌های خرید">
            <li><span aria-hidden="true"><Icon name="Compare" size={16} /></span> فروش گرمی و کیلویی</li>
            <li><span aria-hidden="true"><Icon name="Truck" size={16} /></span> ارسال به سراسر ایران</li>
            <li><span aria-hidden="true"><Icon name="Lock" size={16} /></span> پرداخت امن</li>
          </ul>
        </div>

        <div className="footer-support">
          <h2>پشتیبانی</h2>
          {settings?.supportPhone ? (
            <a className="footer-action" href={`tel:${settings.supportPhone.replace(/\s+/g, '')}`}>
              <span aria-hidden="true"><Icon name="Phone" size={20} /></span>
              <span>
                <small>تماس تلفنی</small>
                <strong dir="ltr">{settings.supportPhone}</strong>
              </span>
            </a>
          ) : null}
          {settings?.supportEmail ? (
            <a className="footer-action" href={`mailto:${settings.supportEmail}`}>
              <span aria-hidden="true"><Icon name="Mail" size={20} /></span>
              <span>
                <small>ایمیل</small>
                <strong dir="ltr">{settings.supportEmail}</strong>
              </span>
            </a>
          ) : null}
          {settings?.address ? <p className="footer-address">{settings.address}</p> : null}
        </div>

        {(settings?.telegramUrl || settings?.instagramUrl) ? <div className="footer-next">
          <h2>ما را دنبال کنید</h2>
          <div className="footer-social">
            {settings?.telegramUrl ? <a href={settings.telegramUrl} target="_blank" rel="noreferrer">تلگرام</a> : null}
            {settings?.instagramUrl ? <a href={settings.instagramUrl} target="_blank" rel="noreferrer">اینستاگرام</a> : null}
          </div>
        </div> : null}
      </div>

      <div className="footer-base">
        <small>© {year} · {siteName}</small>
        <nav aria-label="پیوندهای پابرگ">
          <Link to="/about">درباره ما</Link>
          <Link to="/contact">ارتباط با ما</Link>
          <Link to="/pages/rules">قوانین خرید</Link>
        </nav>
      </div>
      {!location.pathname.startsWith('/checkout') ? <TrustBadgeSlot settings={settings} className="footer-trust-badge" /> : null}
    </footer>
  );
}
