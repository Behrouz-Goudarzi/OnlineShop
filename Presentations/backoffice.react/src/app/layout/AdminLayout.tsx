import { useEffect, useState, type ComponentType } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  CreditCard,
  FileText,
  House,
  LayoutGrid,
  LogOut,
  Menu,
  MessageCircle,
  Monitor,
  Moon,
  Package,
  PackageCheck,
  Palette,
  ScrollText,
  Scale,
  Settings,
  ShoppingCart,
  Sun,
  Tag,
  TicketPercent,
  Truck,
  User,
  Users,
  X
} from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { canUseBackOffice } from '../../auth/permissions';
import { useTheme } from '../../lib/theme';
import { useToast } from '../../components/ui/ToastProvider';
import styles from './AdminLayout.module.css';

interface NavItem {
  to: string;
  label: string;
  icon: ComponentType<{ className?: string }>;
  end?: boolean;
}

const backOfficeNav: NavItem[] = [
  { to: '/', label: 'نمای کلی', icon: House, end: true },
  { to: '/catalog', label: 'محصولات و دسته‌ها', icon: Package },
  { to: '/orders', label: 'سفارش‌ها', icon: ShoppingCart },
  { to: '/customers', label: 'کاربران', icon: Users },
  { to: '/inventory', label: 'انبار', icon: Package },
  { to: '/accounting', label: 'حسابداری', icon: Scale },
  { to: '/payments', label: 'پرداخت‌ها', icon: CreditCard },
  { to: '/content', label: 'محتوا و استوری', icon: FileText },
  { to: '/engagement', label: 'نظرات و پیام‌ها', icon: MessageCircle },
  { to: '/advertising', label: 'تبلیغات', icon: Tag },
  { to: '/promotions/coupons', label: 'کدهای تخفیف', icon: TicketPercent },
  { to: '/returns', label: 'مرجوعی‌ها', icon: PackageCheck },
  { to: '/shipping', label: 'ارسال و تحویل', icon: Truck },
  { to: '/reports', label: 'گزارش‌ها', icon: LayoutGrid },
  { to: '/settings', label: 'تنظیمات', icon: Settings },
  { to: '/style-guide', label: 'راهنمای ظاهر', icon: Palette },
  { to: '/audit', label: 'ردپای حسابرسی', icon: ScrollText }
];

const warehouseNav: NavItem[] = [
  { to: '/inventory', label: 'انبار', icon: Package }
];

const titles: Record<string, string> = {
  '/': 'نمای کلی',
  '/catalog': 'محصولات و دسته‌ها',
  '/orders': 'سفارش‌ها',
  '/customers': 'کاربران',
  '/inventory': 'انبار',
  '/accounting': 'حسابداری',
  '/payments': 'پرداخت‌ها',
  '/content': 'محتوا و استوری',
  '/engagement': 'نظرات و پیام‌ها',
  '/advertising': 'تبلیغات',
  '/promotions/coupons': 'کدهای تخفیف',
  '/returns': 'مرجوعی‌ها',
  '/shipping': 'ارسال و تحویل',
  '/reports': 'گزارش‌ها',
  '/settings': 'تنظیمات',
  '/account': 'حساب من',
  '/style-guide': 'راهنمای ظاهر',
  '/audit': 'ردپای حسابرسی'
};

export function AdminLayout() {
  const { user, logout } = useAuth();
  const { preference, setPreference } = useTheme();
  const { notify } = useToast();
  const location = useLocation();
  const navigate = useNavigate();
  const [navOpen, setNavOpen] = useState(false);
  const [signingOut, setSigningOut] = useState(false);

  const backOffice = canUseBackOffice(user);
  const nav = backOffice ? backOfficeNav : warehouseNav;
  const title = titles[location.pathname] ?? 'پنل مدیریت';
  const ThemeIcon = preference === 'dark' ? Moon : preference === 'light' ? Sun : Monitor;

  useEffect(() => {
    setNavOpen(false);
  }, [location.pathname]);

  const cycleTheme = () => {
    const next = preference === 'system' ? 'light' : preference === 'light' ? 'dark' : 'system';
    setPreference(next);
  };

  const signOut = async () => {
    setSigningOut(true);
    try {
      await logout();
      navigate('/login', { replace: true });
      notify('از حساب خارج شدید.', 'success');
    } finally {
      setSigningOut(false);
    }
  };

  return (
    <div className={styles.frame}>
      <a className="visually-hidden" href="#main-content">رفتن به محتوای اصلی</a>

      <aside className={`${styles.sidebar} ${navOpen ? styles.sidebarOpen : ''}`} aria-label="ناوبری پنل">
        <div className={styles.sidebarHead}>
          <div className={styles.brand}>
            <span className={styles.brandMark} aria-hidden="true">ف</span>
            <div>
              <strong>پنل مدیریت</strong>
              <span>فروشگاه آنلاین</span>
            </div>
          </div>
          <button type="button" className={`${styles.iconButton} ${styles.closeNav}`} onClick={() => setNavOpen(false)} aria-label="بستن ناوبری">
            <X aria-hidden="true" />
          </button>
        </div>

        <nav className={styles.nav}>
          {nav.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                end={item.end}
                className={({ isActive }) => `${styles.navLink} ${isActive ? styles.navLinkActive : ''}`}
              >
                <Icon className={styles.navIcon} aria-hidden="true" />
                <span>{item.label}</span>
              </NavLink>
            );
          })}
        </nav>

        <div className={styles.sidebarFoot}>
          <NavLink to="/account" className={({ isActive }) => `${styles.accountLink} ${isActive ? styles.accountLinkActive : ''}`}>
            <User aria-hidden="true" />
            <span>
              <strong>{user?.displayName || 'حساب من'}</strong>
              <small>{user?.email}</small>
            </span>
          </NavLink>
        </div>
      </aside>

      {navOpen && <button type="button" className={styles.scrim} onClick={() => setNavOpen(false)} aria-label="بستن ناوبری" />}

      <div className={styles.content}>
        <header className={styles.topbar}>
          <div className={styles.topbarStart}>
            <button type="button" className={styles.iconButton} onClick={() => setNavOpen(true)} aria-label="باز کردن ناوبری">
              <Menu aria-hidden="true" />
            </button>
            <h1>{title}</h1>
          </div>
          <div className={styles.topbarActions}>
            <button type="button" className={styles.iconButton} onClick={cycleTheme} aria-label="تغییر ظاهر" title={`ظاهر: ${preference === 'system' ? 'سیستم' : preference === 'dark' ? 'تاریک' : 'روشن'}`}>
              <ThemeIcon aria-hidden="true" />
            </button>
            <button type="button" className={`${styles.iconButton} ${styles.logout}`} onClick={signOut} disabled={signingOut} aria-label="خروج از حساب" title="خروج">
              <LogOut aria-hidden="true" />
            </button>
          </div>
        </header>

        <main id="main-content" className={styles.main}>
          <Outlet />
        </main>
      </div>
    </div>
  );
}
