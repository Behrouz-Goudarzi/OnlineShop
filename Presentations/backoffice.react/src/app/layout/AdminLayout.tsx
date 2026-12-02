import { useCallback, useEffect, useMemo, useState, type ComponentType } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Bell,
  ChevronLeft,
  ChevronRight,
  CreditCard,
  Calculator,
  FileText,
  Gift,
  House,
  LayoutGrid,
  LogOut,
  MoreHorizontal,
  Menu,
  MessageCircle,
  Monitor,
  Moon,
  Package,
  PackageCheck,
  Palette,
  ScrollText,
  Scale,
  Search,
  ShieldAlert,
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
import { canUseBackOffice, canUseCashier } from '../../auth/permissions';
import { useTheme } from '../../lib/theme';
import { useToast } from '../../components/ui/ToastProvider';
import { Button, CommandPalette, Drawer, IconButton, type CommandItem } from '../../components/ds';
import { getDashboardReport } from '../../api/resources/reports/actions/getDashboardReport';
import type { KpiSnapshot } from '../../api/resources/reports/types';
import { formatNumber } from '../../lib/format';
import styles from './AdminLayout.module.css';
import { getMobilePrimaryTabs } from './mobileNavigation';

interface NavItem {
  to: string;
  label: string;
  icon: ComponentType<{ className?: string }>;
  end?: boolean;
}

interface NavGroup {
  label: string;
  items: NavItem[];
}

/** Grouped the way the work is done, not the way the database is shaped. */
const backOfficeNav: NavGroup[] = [
  {
    label: 'فروش',
    items: [
      { to: '/', label: 'نمای کلی', icon: House, end: true },
      { to: '/orders', label: 'سفارش‌ها', icon: ShoppingCart },
      { to: '/pos', label: 'صندوق فروش', icon: Calculator },
      { to: '/returns', label: 'مرجوعی‌ها', icon: PackageCheck },
      { to: '/payments', label: 'پرداخت‌ها', icon: CreditCard }
    ]
  },
  {
    label: 'کاتالوگ و انبار',
    items: [
      { to: '/catalog', label: 'محصولات و دسته‌ها', icon: Package },
      { to: '/inventory', label: 'انبار', icon: Package }
    ]
  },
  {
    label: 'بازاریابی',
    items: [
      { to: '/promotions/coupons', label: 'کدهای تخفیف', icon: TicketPercent },
      { to: '/content', label: 'محتوا و استوری', icon: FileText },
      { to: '/advertising', label: 'تبلیغات', icon: Tag },
      { to: '/engagement', label: 'نظرات و پیام‌ها', icon: MessageCircle }
    ]
  },
  {
    label: 'عملیات',
    items: [
      { to: '/accounting', label: 'حسابداری', icon: Scale },
      { to: '/shipping', label: 'ارسال و تحویل', icon: Truck },
      { to: '/reports', label: 'گزارش‌ها', icon: LayoutGrid }
    ]
  },
  {
    label: 'مدیریت',
    items: [
      { to: '/customers', label: 'کاربران', icon: Users },
      { to: '/loyalty', label: 'وفاداری مشتریان', icon: Gift },
      { to: '/settings', label: 'تنظیمات', icon: Settings },
      { to: '/style-guide', label: 'راهنمای ظاهر', icon: Palette },
      { to: '/audit', label: 'ردپای حسابرسی', icon: ScrollText }
    ]
  }
];

const warehouseNav: NavGroup[] = [
  { label: 'انبار', items: [{ to: '/inventory', label: 'انبار', icon: Package }] }
];
const cashierNav: NavGroup[] = [
  { label: 'فروش', items: [{ to: '/pos', label: 'صندوق فروش', icon: Calculator }] }
];
const impersonationNav: NavGroup[] = [
  { label: 'مشاهدهٔ محدود', items: [{ to: '/impersonation', label: 'حساب مشتری', icon: User }] }
];

const titles: Record<string, string> = {
  '/': 'نمای کلی',
  '/catalog': 'محصولات و دسته‌ها',
  '/orders': 'سفارش‌ها',
  '/pos': 'صندوق فروش',
  '/customers': 'کاربران',
  '/impersonation': 'مشاهدهٔ فقط‌خواندنی',
  '/inventory': 'انبار',
  '/accounting': 'حسابداری',
  '/payments': 'پرداخت‌ها',
  '/content': 'محتوا و استوری',
  '/engagement': 'نظرات و پیام‌ها',
  '/advertising': 'تبلیغات',
  '/promotions/coupons': 'کدهای تخفیف',
  '/loyalty': 'وفاداری مشتریان',
  '/returns': 'مرجوعی‌ها',
  '/shipping': 'ارسال و تحویل',
  '/reports': 'گزارش‌ها',
  '/settings': 'تنظیمات',
  '/account': 'حساب من',
  '/style-guide': 'راهنمای ظاهر',
  '/audit': 'ردپای حسابرسی'
};

const compactKey = 'onlineshop.backoffice.compact';

/** The action center lines. Every row answers "what is waiting and where do I go". */
const actionRows: Array<{ to: string; label: string; hint: string; pick: (kpi: KpiSnapshot) => number }> = [
  { to: '/orders?status=PendingPayment', label: 'در انتظار پرداخت', hint: 'پیگیری پرداخت ناتمام', pick: (kpi) => kpi.pendingPayment },
  { to: '/orders?status=Paid', label: 'آمادهٔ ارسال', hint: 'بسته‌بندی و تحویل به پست', pick: (kpi) => kpi.awaitingShipment },
  { to: '/orders?status=Refunded', label: 'مرجوع‌شده', hint: 'بررسی و تسویهٔ مرجوعی', pick: (kpi) => kpi.refunded },
  { to: '/orders?status=Canceled', label: 'لغو‌شده', hint: 'پیگیری علت لغو', pick: (kpi) => kpi.canceled }
];

export function AdminLayout() {
  const { user, logout, impersonating, endImpersonation } = useAuth();
  const { preference, setPreference } = useTheme();
  const { notify } = useToast();
  const location = useLocation();
  const navigate = useNavigate();
  const [navOpen, setNavOpen] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [centerOpen, setCenterOpen] = useState(false);
  const [kpi, setKpi] = useState<KpiSnapshot | null>(null);
  const [compact, setCompact] = useState(() => {
    try {
      return window.localStorage.getItem(compactKey) === '1';
    } catch {
      return false;
    }
  });

  const backOffice = canUseBackOffice(user);
  const cashier = canUseCashier(user);
  const nav = impersonating ? impersonationNav : backOffice ? backOfficeNav : cashier ? cashierNav : warehouseNav;
  const flatNav = useMemo(() => nav.flatMap((group) => group.items), [nav]);
  const mobileTabs = useMemo(() => getMobilePrimaryTabs(new Set(flatNav.map((item) => item.to))), [flatNav]);
  const title = titles[location.pathname] ?? 'پنل مدیریت';
  const ThemeIcon = preference === 'dark' ? Moon : preference === 'light' ? Sun : Monitor;

  useEffect(() => {
    setNavOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    try {
      window.localStorage.setItem(compactKey, compact ? '1' : '0');
    } catch {
      // A blocked storage only costs the preference, never the layout.
    }
  }, [compact]);

  useEffect(() => {
    if (!backOffice) return;
    const controller = new AbortController();
    getDashboardReport({}, controller.signal)
      .then((report) => setKpi(report.current))
      .catch(() => undefined);
    return () => controller.abort();
  }, [backOffice, location.pathname]);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        setPaletteOpen((current) => !current);
      }
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, []);

  const cycleTheme = useCallback(() => {
    setPreference(preference === 'system' ? 'light' : preference === 'light' ? 'dark' : 'system');
  }, [preference, setPreference]);

  const signOut = useCallback(async () => {
    setSigningOut(true);
    try {
      await logout();
      navigate('/login', { replace: true });
      notify('از حساب خارج شدید.', 'success');
    } finally {
      setSigningOut(false);
    }
  }, [logout, navigate, notify]);

  const commands: CommandItem[] = useMemo(
    () => [
      ...flatNav.map((item) => ({
        id: `nav-${item.to}`,
        label: item.label,
        group: 'رفتن به',
        hint: item.to,
        keywords: [item.to],
        run: () => navigate(item.to)
      })),
      ...(backOffice
        ? [
            { id: 'new-product', label: 'افزودن محصول', group: 'کارها', keywords: ['catalog', 'new'], run: () => navigate('/catalog/new') },
            { id: 'new-coupon', label: 'کد تخفیف تازه', group: 'کارها', keywords: ['coupon'], run: () => navigate('/promotions/coupons') },
            { id: 'sales-report', label: 'گزارش فروش', group: 'کارها', hint: 'Ctrl+K', keywords: ['report'], run: () => navigate('/reports') },
            { id: 'open-center', label: 'مرکز اقدام‌ها', group: 'کارها', run: () => setCenterOpen(true) }
          ]
        : []),
      { id: 'theme', label: 'تغییر پوسته', group: 'کارها', run: cycleTheme },
      { id: 'logout', label: 'خروج از حساب', group: 'کارها', run: () => { void signOut(); } }
    ],
    [backOffice, cycleTheme, flatNav, navigate, signOut]
  );

  const pendingTotal = kpi ? kpi.pendingPayment + kpi.awaitingShipment : 0;

  return (
    <div className={`${styles.frame} ${compact ? styles.compact : ''}`}>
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
          <button
            type="button"
            className={`${styles.iconButton} ${styles.collapseNav}`}
            onClick={() => setCompact((current) => !current)}
            aria-pressed={compact}
            aria-label={compact ? 'باز کردن نوار کنار' : 'جمع کردن نوار کنار'}
          >
            {compact ? <ChevronLeft aria-hidden="true" /> : <ChevronRight aria-hidden="true" />}
          </button>
          <button type="button" className={`${styles.iconButton} ${styles.closeNav}`} onClick={() => setNavOpen(false)} aria-label="بستن ناوبری">
            <X aria-hidden="true" />
          </button>
        </div>

        <nav className={styles.nav}>
          {nav.map((group) => (
            <div key={group.label} className={styles.navGroup}>
              <p className={styles.navGroupLabel}>{group.label}</p>
              {group.items.map((item) => {
                const Icon = item.icon;
                return (
                  <NavLink
                    key={item.to}
                    to={item.to}
                    end={item.end}
                    title={item.label}
                    className={({ isActive }) => `${styles.navLink} ${isActive ? styles.navLinkActive : ''}`}
                  >
                    <Icon className={styles.navIcon} aria-hidden="true" />
                    <span>{item.label}</span>
                  </NavLink>
                );
              })}
            </div>
          ))}
        </nav>

        {!impersonating && <div className={styles.sidebarFoot}>
            <NavLink to="/account" className={({ isActive }) => `${styles.accountLink} ${isActive ? styles.accountLinkActive : ''}`}>
              <User aria-hidden="true" />
              <span>
                <strong>{user?.displayName || 'حساب من'}</strong>
                <small>{user?.email}</small>
              </span>
            </NavLink>
          </div>}
      </aside>

      {navOpen && <button type="button" className={styles.scrim} onClick={() => setNavOpen(false)} aria-label="بستن ناوبری" />}

      <div className={styles.content}>
        <header className={styles.topbar}>
          <div className={styles.topbarStart}>
            <button type="button" className={styles.iconButton} onClick={() => setNavOpen(true)} aria-label="باز کردن ناوبری">
              <Menu aria-hidden="true" />
            </button>
            <h1>{title}</h1>
            <button
              type="button"
              className={styles.searchButton}
              onClick={() => setPaletteOpen(true)}
              aria-label="جستجوی سریع"
            >
              <Search aria-hidden="true" />
              <span>جستجوی بخش یا کار…</span>
              <kbd>Ctrl+K</kbd>
            </button>
          </div>
          {impersonating && (
            <div className={styles.impersonationBar} role="status">
              <span><ShieldAlert size={16} aria-hidden="true" /> مشاهدهٔ فقط‌خواندنی فعال</span>
              <Button size="sm" variant="danger" onClick={() => { void endImpersonation().then(() => navigate('/customers')); }}>بازگشت به مدیر</Button>
            </div>
          )}
          <div className={styles.topbarActions}>
            {!impersonating && <button
              type="button"
              className={styles.iconButton}
              onClick={() => setCenterOpen(true)}
              aria-label={pendingTotal > 0 ? `مرکز اقدام‌ها، ${pendingTotal} کار در انتظار` : 'مرکز اقدام‌ها'}
              title="مرکز اقدام‌ها"
            >
              <Bell aria-hidden="true" />
              {pendingTotal > 0 && <span className={styles.badge}>{formatNumber(pendingTotal)}</span>}
            </button>}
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

      <nav className={styles.mobileNav} aria-label="ناوبری سریع موبایل">
        {mobileTabs.map((item) => {
          const Icon = item.icon;
          return (
            <NavLink key={item.to} to={item.to} end={item.end} onClick={() => setNavOpen(false)}>
              <Icon aria-hidden="true" />
              <span>{item.label}</span>
            </NavLink>
          );
        })}
        <button type="button" onClick={() => setNavOpen(true)} aria-label="بیشتر" aria-expanded={navOpen}>
          <MoreHorizontal aria-hidden="true" />
          <span>بیشتر</span>
        </button>
      </nav>

      <CommandPalette open={paletteOpen} commands={commands} onClose={() => setPaletteOpen(false)} />

      <Drawer
        open={centerOpen}
        title="مرکز اقدام‌ها"
        onClose={() => setCenterOpen(false)}
        footer={<IconButton label="بستن" icon={<X size={18} aria-hidden="true" />} onClick={() => setCenterOpen(false)} />}
      >
        {kpi ? (
          <ul className={styles.actions}>
            {actionRows.map((row) => (
              <li key={row.to}>
                <Link to={row.to} onClick={() => setCenterOpen(false)}>
                  <span>
                    <strong>{row.label}</strong>
                    <small>{row.hint}</small>
                  </span>
                  <strong className={styles.actionCount}>{formatNumber(row.pick(kpi))}</strong>
                </Link>
              </li>
            ))}
          </ul>
        ) : (
          <p className={styles.muted}>در حال بارگذاری کارهای در انتظار…</p>
        )}
      </Drawer>
    </div>
  );
}
