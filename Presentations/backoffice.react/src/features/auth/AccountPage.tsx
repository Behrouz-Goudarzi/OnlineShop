import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { KeyRound, LoaderCircle, UserRound } from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { useToast } from '../../components/ui/ToastProvider';
import { isRequired, isStrongEnoughPassword } from '../../lib/validation';
import styles from './AccountPage.module.css';

export function AccountPage() {
  const { user, updateProfile, changePassword } = useAuth();
  const { notify } = useToast();
  const navigate = useNavigate();

  const [displayName, setDisplayName] = useState(user?.displayName ?? '');
  const [profileBusy, setProfileBusy] = useState(false);
  const [profileError, setProfileError] = useState<string | null>(null);

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [repeatPassword, setRepeatPassword] = useState('');
  const [passwordBusy, setPasswordBusy] = useState(false);
  const [passwordError, setPasswordError] = useState<string | null>(null);

  const saveProfile = async (event: FormEvent) => {
    event.preventDefault();
    setProfileError(null);
    if (!isRequired(displayName)) { setProfileError('نام نمایشی الزامی است.'); return; }
    setProfileBusy(true);
    try {
      await updateProfile(displayName.trim());
      notify('نام نمایشی ذخیره شد.', 'success');
    } catch (cause) {
      setProfileError(cause instanceof Error ? cause.message : 'ذخیرهٔ پروفایل انجام نشد.');
    } finally {
      setProfileBusy(false);
    }
  };

  const savePassword = async (event: FormEvent) => {
    event.preventDefault();
    setPasswordError(null);
    if (!isRequired(currentPassword)) { setPasswordError('رمز عبور فعلی را وارد کنید.'); return; }
    if (!isStrongEnoughPassword(newPassword)) {
      setPasswordError('رمز تازه باید حداقل ۸ نویسه و شامل حرف و رقم باشد.');
      return;
    }
    if (newPassword !== repeatPassword) { setPasswordError('تکرار رمز تازه مطابقت ندارد.'); return; }
    setPasswordBusy(true);
    try {
      await changePassword({ currentPassword, newPassword });
      notify('رمز عبور تغییر کرد؛ دوباره وارد شوید.', 'success');
      navigate('/login', { replace: true });
    } catch (cause) {
      setPasswordError(cause instanceof Error ? cause.message : 'تغییر رمز عبور انجام نشد.');
    } finally {
      setPasswordBusy(false);
    }
  };

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>حساب من</h1>
          <p>مشخصات نمایشی و امنیت حساب را مدیریت کنید.</p>
        </div>
      </header>

      <div className={styles.grid}>
        <section className="panel" aria-labelledby="profile-title">
          <div className={styles.sectionHead}>
            <UserRound aria-hidden="true" />
            <div>
              <h2 id="profile-title">مشخصات</h2>
              <p>ایمیل حساب قابل ویرایش نیست.</p>
            </div>
          </div>
          <form className={styles.form} onSubmit={saveProfile} noValidate>
            <div className="field">
              <label htmlFor="display-name">نام نمایشی</label>
              <input id="display-name" value={displayName} onChange={(event) => setDisplayName(event.target.value)} disabled={profileBusy} />
            </div>
            <div className="field">
              <label htmlFor="account-email">ایمیل</label>
              <input id="account-email" value={user?.email ?? ''} dir="ltr" readOnly disabled />
            </div>
            {profileError && <p className={styles.error} role="alert">{profileError}</p>}
            <button className="button" type="submit" disabled={profileBusy}>
              {profileBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              ذخیرهٔ مشخصات
            </button>
          </form>
        </section>

        <section className="panel" aria-labelledby="password-title">
          <div className={styles.sectionHead}>
            <KeyRound aria-hidden="true" />
            <div>
              <h2 id="password-title">تغییر رمز عبور</h2>
              <p>پس از تغییر رمز، همهٔ نشست‌ها باطل می‌شوند.</p>
            </div>
          </div>
          <form className={styles.form} onSubmit={savePassword} noValidate>
            <div className="field">
              <label htmlFor="current-password">رمز عبور فعلی</label>
              <input id="current-password" type="password" dir="ltr" autoComplete="current-password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} disabled={passwordBusy} />
            </div>
            <div className="field">
              <label htmlFor="new-password">رمز عبور تازه</label>
              <input id="new-password" type="password" dir="ltr" autoComplete="new-password" value={newPassword} onChange={(event) => setNewPassword(event.target.value)} disabled={passwordBusy} />
              <span className="hint">حداقل ۸ نویسه، شامل حرف و رقم.</span>
            </div>
            <div className="field">
              <label htmlFor="repeat-password">تکرار رمز تازه</label>
              <input id="repeat-password" type="password" dir="ltr" autoComplete="new-password" value={repeatPassword} onChange={(event) => setRepeatPassword(event.target.value)} disabled={passwordBusy} />
            </div>
            {passwordError && <p className={styles.error} role="alert">{passwordError}</p>}
            <button className="button" type="submit" disabled={passwordBusy}>
              {passwordBusy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              تغییر رمز عبور
            </button>
          </form>
        </section>
      </div>

      <section className="panel">
        <h2 className={styles.rolesTitle}>نقش‌های حساب</h2>
        <div className={styles.roles}>
          {user?.roles.length ? user.roles.map((role) => <span key={role}>{role}</span>) : <span>—</span>}
        </div>
      </section>
    </div>
  );
}
