import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { changePassword } from '../api/resources/auth/actions/changePassword';
import { updateProfile } from '../api/resources/auth/actions/updateProfile';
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
  const [saving, setSaving] = useState(false);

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
    setPasswordMessage(null);
    try {
      await changePassword(currentPassword, newPassword);
      setCurrentPassword('');
      setNewPassword('');
      setPasswordMessage('رمز عبور تغییر کرد.');
    } catch (failure) {
      setPasswordError(errorMessage(failure));
    } finally {
      setSaving(false);
    }
  }

  async function signOut() {
    await logout();
    navigate('/', { replace: true });
  }

  return (
    <>
      <Seo title="حساب کاربری | فروشگاه" noIndex />
      <header className="page-heading">
        <p className="eyebrow">حساب من</p>
        <h1>سلام {user?.displayName || 'دوست عزیز'}</h1>
        <p dir="ltr">{user?.email}</p>
      </header>

      <div className="account-grid">
        <section className="account-card">
          <h2>اطلاعات حساب</h2>
          <label htmlFor="displayName">نام نمایشی</label>
          <input id="displayName" value={displayName} onChange={(event) => setDisplayName(event.target.value)} />
          {profileError ? <p className="inline-error" role="alert">{profileError}</p> : null}
          {profileMessage ? <p className="inline-note" role="status">{profileMessage}</p> : null}
          <button type="button" className="button button-primary" disabled={saving || !displayName.trim()} onClick={saveProfile}>
            ذخیره تغییرات
          </button>
        </section>

        <section className="account-card">
          <h2>تغییر رمز عبور</h2>
          <label htmlFor="currentPassword">رمز فعلی</label>
          <input id="currentPassword" type="password" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} />
          <label htmlFor="newPassword">رمز جدید</label>
          <input id="newPassword" type="password" autoComplete="new-password" value={newPassword} onChange={(event) => setNewPassword(event.target.value)} />
          {passwordError ? <p className="inline-error" role="alert">{passwordError}</p> : null}
          {passwordMessage ? <p className="inline-note" role="status">{passwordMessage}</p> : null}
          <button type="button" className="button button-secondary" disabled={saving || !currentPassword || !newPassword} onClick={savePassword}>
            تغییر رمز
          </button>
        </section>

        <section className="account-card">
          <h2>میان‌برهای من</h2>
          <div className="account-links">
            <Link to="/orders">سفارش‌های من</Link>
            <Link to="/wishlist">ذخیره‌شده‌ها</Link>
            <Link to="/compare">مقایسه محصولات</Link>
          </div>
          <button type="button" className="button button-danger" onClick={signOut}>خروج از حساب</button>
        </section>
      </div>
    </>
  );
}
