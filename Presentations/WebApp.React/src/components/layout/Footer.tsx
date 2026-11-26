import { Link } from 'react-router-dom';
import { APP_NAME } from '../../api/config';
import type { PublicSiteSettings } from '../../api/types';

export function Footer({ settings }: { settings: PublicSiteSettings | null }) {
  return (
    <footer className="site-footer">
      <div className="shell footer-inner">
        <div>
          <strong>{settings?.siteName || APP_NAME}</strong>
          <p>{settings?.siteDescription || 'خوبی‌های هر روز، تازه و باکیفیت.'}</p>
        </div>
        <nav aria-label="پیوندهای پابرگ">
          <Link to="/stories">دستور پخت‌ها</Link>
          <Link to="/pages/about">درباره ما</Link>
          <Link to="/pages/contact">تماس با ما</Link>
          <Link to="/pages/rules">قوانین خرید</Link>
          <Link to="/orders">سفارش‌های من</Link>
          <Link to="/account">حساب کاربری</Link>
        </nav>
        <div className="footer-contact">
          {settings?.supportPhone ? <span dir="ltr">{settings.supportPhone}</span> : null}
          {settings?.supportEmail ? <span dir="ltr">{settings.supportEmail}</span> : null}
        </div>
      </div>
    </footer>
  );
}
