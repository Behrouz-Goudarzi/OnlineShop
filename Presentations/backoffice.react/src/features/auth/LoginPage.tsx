import { useState, type FormEvent } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router-dom';
import { Eye, EyeOff, KeyRound, LoaderCircle, LockKeyhole } from 'lucide-react';
import { useAuth } from '../../auth/AuthProvider';
import { landingPathFor } from '../../auth/permissions';
import { isEmail, isRequired, safeInternalPath } from '../../lib/validation';
import { APP_NAME } from '../../api/config';
import styles from './LoginPage.module.css';

type Mode = 'password' | 'otp';

interface LoginLocationState {
  from?: string;
}

export function LoginPage() {
  const { status, user, authError, login, requestOtp, verifyOtp } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from = safeInternalPath((location.state as LoginLocationState | null)?.from);

  const [mode, setMode] = useState<Mode>('password');
  const [otpSent, setOtpSent] = useState(false);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [devCode, setDevCode] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (status === 'authenticated' && user) {
    return <Navigate to={from ?? landingPathFor(user)} replace />;
  }

  const switchMode = (next: Mode) => {
    if (busy) return;
    setMode(next);
    setError(null);
    setNotice(null);
    setCode('');
    setOtpSent(false);
    setDevCode(null);
  };

  const finish = (nextUser: Parameters<typeof landingPathFor>[0]) => {
    navigate(from ?? landingPathFor(nextUser), { replace: true });
  };

  const submitPassword = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    if (!isEmail(email)) { setError('ایمیل معتبر وارد کنید.'); return; }
    if (!isRequired(password)) { setError('رمز عبور را وارد کنید.'); return; }
    setBusy(true);
    try {
      finish(await login(email.trim(), password));
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'ورود ناموفق بود.');
    } finally {
      setBusy(false);
    }
  };

  const sendCode = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    if (!isEmail(email)) { setError('ایمیل معتبر وارد کنید.'); return; }
    setBusy(true);
    try {
      const response = await requestOtp(email.trim());
      setOtpSent(true);
      setDevCode(response.developmentCode ?? null);
      setNotice(response.message || 'کد یک‌بارمصرف ارسال شد.');
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'ارسال کد انجام نشد.');
    } finally {
      setBusy(false);
    }
  };

  const submitCode = async (event: FormEvent) => {
    event.preventDefault();
    setError(null);
    if (!/^\d{4,8}$/.test(code.trim())) { setError('کد یک‌بارمصرف را کامل وارد کنید.'); return; }
    setBusy(true);
    try {
      finish(await verifyOtp(email.trim(), code.trim()));
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'کد واردشده معتبر نیست.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className={styles.page}>
      <section className={styles.card} aria-labelledby="login-title">
        <header className={styles.brand}>
          <span className={styles.mark} aria-hidden="true"><LockKeyhole /></span>
          <div>
            <p className={styles.eyebrow}>{APP_NAME}</p>
            <h1 id="login-title">ورود به پنل مدیریت</h1>
            <p className={styles.subtitle}>دسترسی محدود به کارکنان فروشگاه</p>
          </div>
        </header>

        <div className={styles.tabs} role="tablist" aria-label="روش ورود">
          <button
            type="button"
            role="tab"
            aria-selected={mode === 'password'}
            className={mode === 'password' ? styles.activeTab : styles.tab}
            onClick={() => switchMode('password')}
          >
            رمز عبور
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={mode === 'otp'}
            className={mode === 'otp' ? styles.activeTab : styles.tab}
            onClick={() => switchMode('otp')}
          >
            کد یک‌بارمصرف
          </button>
        </div>

        {(authError || error) && <p className={styles.error} role="alert">{error ?? authError}</p>}
        {notice && <p className={styles.notice} role="status">{notice}</p>}
        {devCode && <p className={styles.devCode}>کد آزمایشی: <bdi>{devCode}</bdi></p>}

        {mode === 'password' ? (
          <form className={styles.form} onSubmit={submitPassword} noValidate>
            <div className="field">
              <label htmlFor="email">ایمیل</label>
              <input
                id="email"
                type="email"
                value={email}
                autoComplete="username"
                dir="ltr"
                inputMode="email"
                enterKeyHint="next"
                onChange={(event) => setEmail(event.target.value)}
                disabled={busy}
              />
            </div>
            <div className="field">
              <label htmlFor="password">رمز عبور</label>
              <div className={styles.passwordRow}>
                <input
                  id="password"
                  type={showPassword ? 'text' : 'password'}
                  value={password}
                  autoComplete="current-password"
                  dir="ltr"
                  enterKeyHint="go"
                  onChange={(event) => setPassword(event.target.value)}
                  disabled={busy}
                />
                <button
                  type="button"
                  className={styles.reveal}
                  aria-label={showPassword ? 'پنهان کردن رمز' : 'نمایش رمز'}
                  onClick={() => setShowPassword((current) => !current)}
                  tabIndex={-1}
                >
                  {showPassword ? <EyeOff aria-hidden="true" /> : <Eye aria-hidden="true" />}
                </button>
              </div>
            </div>
            <button className={`button ${styles.submit}`} type="submit" disabled={busy}>
              {busy ? <LoaderCircle className={styles.spinner} aria-hidden="true" /> : <KeyRound aria-hidden="true" />}
              {busy ? 'در حال ورود…' : 'ورود'}
            </button>
          </form>
        ) : (
          <form className={styles.form} onSubmit={otpSent ? submitCode : sendCode} noValidate>
            <div className="field">
              <label htmlFor="otp-email">ایمیل</label>
              <input
                id="otp-email"
                type="email"
                value={email}
                autoComplete="username"
                dir="ltr"
                inputMode="email"
                enterKeyHint="next"
                onChange={(event) => setEmail(event.target.value)}
                disabled={busy || otpSent}
              />
            </div>
            {otpSent && (
              <div className="field">
                <label htmlFor="otp-code">کد یک‌بارمصرف</label>
                <input
                  id="otp-code"
                  value={code}
                  autoComplete="one-time-code"
                  dir="ltr"
                  inputMode="numeric"
                  enterKeyHint="go"
                  maxLength={8}
                  onChange={(event) => setCode(event.target.value)}
                  disabled={busy}
                />
              </div>
            )}
            <button className={`button ${styles.submit}`} type="submit" disabled={busy}>
              {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
              {busy ? 'در حال ارسال…' : otpSent ? 'تأیید و ورود' : 'ارسال کد'}
            </button>
            {otpSent && (
              <button type="button" className="button button-secondary" onClick={() => { setOtpSent(false); setCode(''); setNotice(null); }} disabled={busy}>
                تغییر ایمیل
              </button>
            )}
          </form>
        )}

        <p className={styles.footnote}>
          این پنل فقط برای حساب‌های دارای نقش مدیریتی، پشتیبانی یا انبار است.
        </p>
      </section>
    </main>
  );
}
