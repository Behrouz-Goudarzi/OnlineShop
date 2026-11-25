import { useState } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { Seo } from '../components/ui/Seo';
import { useAuth } from '../auth/AuthProvider';

type Mode = 'login' | 'register' | 'otp';

export function LoginPage() {
  const { login, registerAndLogin, requestOtp, verifyOtp, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? '/';

  const [mode, setMode] = useState<Mode>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [code, setCode] = useState('');
  const [otpSent, setOtpSent] = useState(false);
  const [hint, setHint] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (isAuthenticated) return <Navigate to={from} replace />;

  async function submit(event: React.FormEvent) {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      if (mode === 'login') {
        await login(email.trim(), password);
      } else if (mode === 'register') {
        await registerAndLogin({ email: email.trim(), password, displayName: displayName.trim() });
      } else if (!otpSent) {
        const challenge = await requestOtp(email.trim());
        setOtpSent(true);
        setHint(challenge.developmentCode ? `کد آزمایشی: ${challenge.developmentCode}` : challenge.message);
        return;
      } else {
        await verifyOtp(email.trim(), code.trim());
      }
      navigate(from, { replace: true });
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <Seo title="ورود و ثبت‌نام | فروشگاه" noIndex />
      <div className="auth-layout">
        <section className="auth-card">
          <p className="eyebrow">خوش آمدید</p>
          <h1>ورود به حساب</h1>
          <div className="tabs" role="tablist">
            <button type="button" role="tab" aria-selected={mode === 'login'} className={mode === 'login' ? 'active' : ''} onClick={() => { setMode('login'); setError(null); }}>
              ورود
            </button>
            <button type="button" role="tab" aria-selected={mode === 'register'} className={mode === 'register' ? 'active' : ''} onClick={() => { setMode('register'); setError(null); }}>
              ثبت‌نام
            </button>
            <button type="button" role="tab" aria-selected={mode === 'otp'} className={mode === 'otp' ? 'active' : ''} onClick={() => { setMode('otp'); setError(null); }}>
              کد یکبارمصرف
            </button>
          </div>

          <form onSubmit={submit} className="auth-form">
            <label htmlFor="email">ایمیل</label>
            <input id="email" type="email" dir="ltr" required autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} />

            {mode === 'register' ? (
              <>
                <label htmlFor="displayName">نام نمایشی</label>
                <input id="displayName" required value={displayName} onChange={(event) => setDisplayName(event.target.value)} />
              </>
            ) : null}

            {mode !== 'otp' ? (
              <>
                <label htmlFor="password">رمز عبور</label>
                <input
                  id="password"
                  type="password"
                  dir="ltr"
                  required
                  autoComplete={mode === 'register' ? 'new-password' : 'current-password'}
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                />
              </>
            ) : null}

            {mode === 'otp' && otpSent ? (
              <>
                <label htmlFor="code">کد ارسال‌شده</label>
                <input id="code" dir="ltr" inputMode="numeric" required value={code} onChange={(event) => setCode(event.target.value)} />
              </>
            ) : null}

            {hint ? <p className="inline-note" role="status">{hint}</p> : null}
            {error ? <p className="inline-error" role="alert">{error}</p> : null}

            <button type="submit" className="button button-primary full-width" disabled={busy}>
              {busy ? 'در حال انجام…' : mode === 'register' ? 'ساخت حساب' : mode === 'otp' ? (otpSent ? 'تأیید کد' : 'ارسال کد') : 'ورود'}
            </button>
          </form>

          <p className="muted">
            با ورود، <Link className="text-link" to="/pages/rules">قوانین خرید</Link> را می‌پذیرید.
          </p>
        </section>
      </div>
    </>
  );
}
