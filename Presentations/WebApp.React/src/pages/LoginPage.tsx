import { useState } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router-dom';
import { errorMessage } from '../api/errors';
import { Button } from '../components/ui/Button';
import { FloatingField, PasswordField } from '../components/ui/FloatingField';
import { OtpInput } from '../components/ui/OtpInput';
import { Seo } from '../components/ui/Seo';
import { useAuth } from '../auth/AuthProvider';

type Mode = 'login' | 'register' | 'otp';

export function LoginPage() {
  const { login, registerAndLogin, requestOtp, verifyOtp, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from
    ?? new URLSearchParams(location.search).get('returnTo')
    ?? '/';

  const [mode, setMode] = useState<Mode>('login');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [code, setCode] = useState('');
  const [otpSent, setOtpSent] = useState(false);
  const [hint, setHint] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [emailTouched, setEmailTouched] = useState(false);

  // skill: input-fields - validate on blur, then keep re-validating while typing.
  const emailError =
    emailTouched && email.trim() !== '' && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())
      ? 'ایمیل معتبر نیست.'
      : null;
  const passwordError =
    mode === 'register' && password !== '' && password.length < 8 ? 'رمز عبور باید حداقل ۸ نویسه باشد.' : null;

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
            {/* skill: input-fields - floating labels keep the field name visible after typing. */}
            <FloatingField
              id="email"
              label="ایمیل"
              type="email"
              dir="ltr"
              required
              autoComplete="email"
              value={email}
              error={emailError}
              onChange={setEmail}
              onBlur={() => setEmailTouched(true)}
            />

            {mode === 'register' ? (
              <FloatingField
                id="displayName"
                label="نام نمایشی"
                required
                autoComplete="name"
                value={displayName}
                onChange={setDisplayName}
              />
            ) : null}

            {mode !== 'otp' ? (
              <PasswordField
                id="password"
                label="رمز عبور"
                required
                autoComplete={mode === 'register' ? 'new-password' : 'current-password'}
                value={password}
                error={passwordError}
                onChange={setPassword}
              />
            ) : null}

            {mode === 'otp' && otpSent ? (
              <div className="otp-block">
                <p className="otp-label">کد شش‌رقمی ارسال‌شده به <span dir="ltr">{email.trim()}</span></p>
                <OtpInput value={code} onChange={setCode} disabled={busy} />
                <p className="field-hint">کد یکبارمصرف را از پیام دریافتی وارد کنید.</p>
                <Button
                  variant="ghost"
                  onClick={() => {
                    setOtpSent(false);
                    setCode('');
                    setHint(null);
                  }}
                >
                  تغییر ایمیل
                </Button>
              </div>
            ) : null}

            {hint ? <p className="inline-note" role="status">{hint}</p> : null}
            {error ? <p className="inline-error" role="alert">{error}</p> : null}
            {busy ? <p className="visually-hidden" role="status" aria-live="polite">در حال انجام…</p> : null}

            {/* skill: button-system - one primary action with a real loading state. */}
            <Button type="submit" block loading={busy} disabled={mode === 'otp' && otpSent && code.length < 6}>
              {busy ? 'در حال انجام…' : mode === 'register' ? 'ساخت حساب' : mode === 'otp' ? (otpSent ? 'تأیید کد' : 'ارسال کد') : 'ورود'}
            </Button>
          </form>

          <p className="muted">
            با ورود، <Link className="text-link" to="/pages/rules">قوانین خرید</Link> را می‌پذیرید.
          </p>
        </section>
      </div>
    </>
  );
}
