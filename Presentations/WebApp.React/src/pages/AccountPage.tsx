import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { Award, CircleUserRound, Clock3, KeyRound, LogOut, ShoppingBag, Sparkles } from 'lucide-react';
import { ApiError, errorMessage } from '../api/errors';
import { changePassword } from '../api/resources/auth/actions/changePassword';
import { updateProfile } from '../api/resources/auth/actions/updateProfile';
import { getMyLoyalty, type LoyaltySummary } from '../api/resources/loyalty/actions/getMyLoyalty';
import { Seo } from '../components/ui/Seo';
import { useAuth } from '../auth/AuthProvider';

export function AccountPage() {
  const { user, logout, reloadUser } = useAuth();
  const navigate = useNavigate();
  const [displayName, setDisplayName] = useState(user?.displayName ?? '');
  const [profileMessage, setProfileMessage] = useState<string | null>(null);
  const [profileError, setProfileError] = useState<string | null>(null);
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [passwordMessage, setPasswordMessage] = useState<string | null>(null);
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [currentPasswordError, setCurrentPasswordError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [loyalty, setLoyalty] = useState<LoyaltySummary | null>(null);
  const [loyaltyError, setLoyaltyError] = useState<string | null>(null);
  const [loyaltyLoading, setLoyaltyLoading] = useState(true);

  useEffect(() => {
    setDisplayName(user?.displayName ?? '');
  }, [user?.id, user?.displayName]);

  useEffect(() => {
    const controller = new AbortController();
    getMyLoyalty(controller.signal)
      .then(setLoyalty)
      .catch((failure: unknown) => {
        if (!controller.signal.aborted) setLoyaltyError(errorMessage(failure));
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoyaltyLoading(false);
      });
    return () => controller.abort();
  }, []);

  async function saveProfile() {
    setSaving(true);
    setProfileError(null);
    setProfileMessage(null);
    try {
      await updateProfile(displayName.trim());
      await reloadUser();
      setProfileMessage('نام نمایشی به‌روزرسانی شد.');
    } catch (failure) {
      setProfileError(errorMessage(failure));
    } finally {
      setSaving(false);
    }
  }

  async function savePassword() {
    setSaving(true);
    setPasswordError(null);
    setCurrentPasswordError(null);
    setPasswordMessage(null);
    try {
      await changePassword(currentPassword, newPassword);
      setCurrentPassword('');
      setNewPassword('');
      setPasswordMessage('رمز عبور تغییر کرد.');
    } catch (failure) {
      const errors = failure instanceof ApiError && failure.details && typeof failure.details === 'object'
        ? (failure.details as { errors?: Record<string, unknown> }).errors
        : undefined;
      const mismatch = errors?.PasswordMismatch;
      if (Array.isArray(mismatch) && typeof mismatch[0] === 'string') setCurrentPasswordError(mismatch[0]);
      else setPasswordError(errorMessage(failure));
    } finally {
      setSaving(false);
    }
  }

  async function signOut() {
    await logout();
    navigate('/', { replace: true });
  }

  const tierNames: Record<string, string> = { Bronze: 'برنزی', Silver: 'نقره‌ای', Gold: 'طلایی', Platinum: 'پلاتینیوم' };
  const progress = loyalty?.nextTier && loyalty.nextTierThreshold > 0
    ? Math.min(100, Math.max(0, (loyalty.windowSpend / loyalty.nextTierThreshold) * 100))
    : 100;

  return (
    <>
      <Seo title="حساب کاربری | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">حساب من</p>
        <h1>سلام {user?.displayName || 'دوست عزیز'}</h1>
        <p dir="ltr">{user?.email}</p>
      </header>

      <div className="account-grid">
        <nav className="account-nav glass" aria-label="بخش‌های حساب کاربری">
          <a className="account-nav__link" href="#account-profile"><CircleUserRound aria-hidden="true" /> اطلاعات حساب</a>
          <a className="account-nav__link" href="#account-loyalty"><Award aria-hidden="true" /> باشگاه مشتریان</a>
          <a className="account-nav__link" href="#account-security"><KeyRound aria-hidden="true" /> امنیت حساب</a>
          <a className="account-nav__link" href="#account-shortcuts"><ShoppingBag aria-hidden="true" /> دسترسی‌های سریع</a>
        </nav>

        <div className="account-content">
        <section id="account-profile" className="account-card glass" aria-labelledby="account-profile-title">
          <h2 id="account-profile-title">اطلاعات حساب</h2>
          <label htmlFor="displayName">نام نمایشی</label>
          <input id="displayName" value={displayName} onChange={(event) => setDisplayName(event.target.value)} />
          {profileError ? <p className="inline-error" role="alert">{profileError}</p> : null}
          {profileMessage ? <p className="inline-note" role="status">{profileMessage}</p> : null}
          <button type="button" className="button button-primary" disabled={saving || !displayName.trim()} onClick={saveProfile}>
            ذخیره تغییرات
          </button>
        </section>

        <section id="account-loyalty" className="account-card glass account-loyalty" aria-labelledby="account-loyalty-title">
          <div className="account-section-title"><span className="account-loyalty__icon"><Sparkles aria-hidden="true" /></span><div><p className="eyebrow">وفاداری به فروشگاه</p><h2 id="account-loyalty-title">باشگاه مشتریان</h2></div></div>
          {loyaltyLoading ? <p className="muted" role="status">در حال دریافت امتیازهای شما…</p> : loyaltyError ? <p className="inline-error" role="alert">{loyaltyError}</p> : loyalty ? <>
            <div className="loyalty-stats">
              <div className="loyalty-stat"><strong className="loyalty-stat__value">{new Intl.NumberFormat('fa-IR').format(loyalty.points)}</strong><span className="loyalty-stat__label">امتیاز قابل استفاده</span></div>
              <div className="loyalty-stat"><strong className="loyalty-stat__value loyalty-stat__value--tier">{tierNames[loyalty.tier] ?? loyalty.tier}</strong><span className="loyalty-stat__label">سطح عضویت</span></div>
            </div>
            {loyalty.nextTier ? <div className="loyalty-progress-wrap">
              <div className="loyalty-progress-label"><span>پیشرفت تا سطح {tierNames[loyalty.nextTier] ?? loyalty.nextTier}</span><span>{new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 0 }).format(loyalty.windowSpend)} از {new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 0 }).format(loyalty.nextTierThreshold)} تومان</span></div>
              <div className="loyalty-progress" role="progressbar" aria-label="پیشرفت تا سطح بعدی" aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.round(progress)}><span className="loyalty-progress__fill" style={{ width: `${progress}%` }} /></div>
            </div> : <p className="inline-note">به بالاترین سطح باشگاه مشتریان رسیده‌اید.</p>}
            <div className="loyalty-ledger"><h3><Clock3 aria-hidden="true" /> تازه‌ترین تغییرات امتیاز</h3>
              {loyalty.recent.length ? <ul>{loyalty.recent.slice(0, 5).map((entry) => <li key={entry.id}><span>{entry.reference || 'تغییر امتیاز'}</span><time dateTime={entry.createdAt}>{new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium' }).format(new Date(entry.createdAt))}</time><strong className={entry.points < 0 ? 'loyalty-points--negative' : ''}>{entry.points > 0 ? '+' : ''}{new Intl.NumberFormat('fa-IR').format(entry.points)}</strong></li>)}</ul> : <p className="muted">هنوز تغییری در امتیازهای شما ثبت نشده است.</p>}
            </div>
          </> : null}
        </section>

        <section id="account-security" className="account-card glass" aria-labelledby="account-security-title">
          <h2 id="account-security-title">تغییر رمز عبور</h2>
          <label htmlFor="currentPassword">رمز فعلی</label>
          <input id="currentPassword" type="password" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} aria-invalid={currentPasswordError ? true : undefined} aria-describedby={currentPasswordError ? 'currentPassword-error' : undefined} />
          {currentPasswordError ? <p id="currentPassword-error" className="inline-error" role="alert">{currentPasswordError}</p> : null}
          <label htmlFor="newPassword">رمز جدید</label>
          <input id="newPassword" type="password" autoComplete="new-password" value={newPassword} onChange={(event) => setNewPassword(event.target.value)} />
          {passwordError ? <p className="inline-error" role="alert">{passwordError}</p> : null}
          {passwordMessage ? <p className="inline-note" role="status">{passwordMessage}</p> : null}
          <button type="button" className="button button-secondary" disabled={saving || !currentPassword || !newPassword} onClick={savePassword}>
            تغییر رمز
          </button>
        </section>

        <section id="account-shortcuts" className="account-card glass" aria-labelledby="account-shortcuts-title">
          <h2 id="account-shortcuts-title">دسترسی‌های سریع</h2>
          <div className="account-links">
            <Link to="/orders">سفارش‌های من</Link>
            <Link to="/wishlist">ذخیره‌شده‌ها</Link>
            <Link to="/compare">مقایسه محصولات</Link>
          </div>
          <button type="button" className="button button-danger" onClick={signOut}><LogOut aria-hidden="true" size={18} /> خروج از حساب</button>
        </section>
        </div>
      </div>
    </>
  );
}
