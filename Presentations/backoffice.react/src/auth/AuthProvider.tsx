import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode
} from 'react';
import { configureApiSession } from '../api/client';
import type { CurrentUser, OtpChallengeResponse, TokenResponse } from '../api/types';
import { getMe } from '../api/resources/auth/actions/getMe';
import { loginBackOffice } from '../api/resources/auth/actions/loginBackOffice';
import { logout as logoutAction } from '../api/resources/auth/actions/logout';
import { refreshSession } from '../api/resources/auth/actions/refreshSession';
import { requestOtp as requestOtpAction } from '../api/resources/auth/actions/requestOtp';
import { verifyOtpBackOffice } from '../api/resources/auth/actions/verifyOtpBackOffice';
import { changePassword as changePasswordAction, type ChangePasswordInput } from '../api/resources/auth/actions/changePassword';
import { updateProfile as updateProfileAction } from '../api/resources/auth/actions/updateProfile';
import { startImpersonation as startImpersonationAction } from '../api/resources/auth/actions/startImpersonation';
import { readSession, writeSession } from './tokenStorage';
import { clearPrivateBrowserData } from '../lib/privateBrowserData';
import { canAccessOperationalPanel, canUseBackOffice, canUseWarehouse, hasAnyRole, hasRole } from './permissions';

type Status = 'loading' | 'anonymous' | 'authenticated';

const NO_ACCESS_MESSAGE = 'این حساب اجازهٔ ورود به پنل مدیریت را ندارد.';

interface AuthContextValue {
  status: Status;
  user: CurrentUser | null;
  isAuthenticated: boolean;
  authError: string | null;
  impersonating: boolean;
  hasRole: (role: string) => boolean;
  login: (email: string, password: string) => Promise<CurrentUser>;
  requestOtp: (email: string) => Promise<OtpChallengeResponse>;
  verifyOtp: (email: string, code: string) => Promise<CurrentUser>;
  logout: () => Promise<void>;
  startImpersonation: (userId: string) => Promise<void>;
  endImpersonation: () => Promise<void>;
  reloadUser: () => Promise<void>;
  updateProfile: (displayName: string) => Promise<void>;
  changePassword: (input: ChangePasswordInput) => Promise<void>;
  clearAuthError: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<Status>('loading');
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [authError, setAuthError] = useState<string | null>(null);
  const [impersonating, setImpersonating] = useState(false);
  const accessToken = useRef<string | null>(null);
  const refreshToken = useRef<string | null>(null);
  const originalSession = useRef<{ accessToken: string; refreshToken: string; user: CurrentUser } | null>(null);
  const booted = useRef(false);

  const clearSession = useCallback((reason?: string) => {
    accessToken.current = null;
    refreshToken.current = null;
    originalSession.current = null;
    writeSession(null);
    setUser(null);
    setStatus('anonymous');
    setImpersonating(false);
    void clearPrivateBrowserData().catch(() => undefined);
    if (reason) setAuthError(reason);
  }, []);

  const applySession = useCallback((tokens: TokenResponse) => {
    accessToken.current = tokens.accessToken;
    refreshToken.current = tokens.refreshToken;
    writeSession({ refreshToken: tokens.refreshToken, expiresAt: tokens.expiresAt });
  }, []);

  const loadUser = useCallback(async () => {
    const me = await getMe();
    if (!canAccessOperationalPanel(me)) {
      clearSession(NO_ACCESS_MESSAGE);
      throw new Error(NO_ACCESS_MESSAGE);
    }
    setUser(me);
    setStatus('authenticated');
    setAuthError(null);
    return me;
  }, [clearSession]);

  const renew = useCallback(async (): Promise<string | null> => {
    if (!refreshToken.current) return null;
    try {
      const tokens = await refreshSession(refreshToken.current);
      applySession(tokens);
      return tokens.accessToken;
    } catch {
      clearSession('نشست شما منقضی شده است. دوباره وارد شوید.');
      return null;
    }
  }, [applySession, clearSession]);

  useEffect(() => {
    configureApiSession({
      getAccessToken: () => accessToken.current,
      refresh: renew,
      onSessionExpired: () => clearSession('نشست شما منقضی شده است. دوباره وارد شوید.')
    });
  }, [clearSession, renew]);

  useEffect(() => {
    if (booted.current) return;
    booted.current = true;
    const persisted = readSession();
    if (!persisted) {
      setStatus('anonymous');
      return;
    }
    refreshToken.current = persisted.refreshToken;
    void (async () => {
      const token = await renew();
      if (!token) return;
      try {
        await loadUser();
      } catch {
        clearSession(NO_ACCESS_MESSAGE);
      }
    })();
  }, [clearSession, loadUser, renew]);

  const login = useCallback(async (email: string, password: string) => {
    setAuthError(null);
    const tokens = await loginBackOffice({ email, password });
    applySession(tokens);
    return loadUser();
  }, [applySession, loadUser]);

  const requestOtp = useCallback((email: string) => requestOtpAction(email), []);

  const verifyOtp = useCallback(async (email: string, code: string) => {
    setAuthError(null);
    const tokens = await verifyOtpBackOffice(email, code);
    applySession(tokens);
    return loadUser();
  }, [applySession, loadUser]);

  const logout = useCallback(async () => {
    const current = originalSession.current?.refreshToken ?? refreshToken.current;
    clearSession();
    try {
      await logoutAction(current);
    } catch {
      // The local session is already gone; a failed revoke must not block sign out.
    }
  }, [clearSession]);

  const startImpersonation = useCallback(async (userId: string) => {
    if (!user || !hasRole(user, 'Admin')) throw new Error('فقط مدیر سامانه می‌تواند مشاهدهٔ نمایشی را آغاز کند.');
    if (originalSession.current) throw new Error('یک نشست مشاهدهٔ نمایشی از قبل فعال است.');
    if (!accessToken.current || !refreshToken.current) throw new Error('نشست مدیر برای این عملیات معتبر نیست.');

    const temporary = await startImpersonationAction(userId);
    const previousSession = { accessToken: accessToken.current, refreshToken: refreshToken.current, user };
    originalSession.current = previousSession;
    accessToken.current = temporary.accessToken;
    refreshToken.current = null;
    try {
      const impersonatedUser = await getMe();
      setUser(impersonatedUser);
      setImpersonating(true);
      setAuthError(null);
      setStatus('authenticated');
    } catch (cause) {
      accessToken.current = previousSession.accessToken;
      refreshToken.current = previousSession.refreshToken;
      originalSession.current = null;
      throw cause;
    }
  }, [user]);

  const endImpersonation = useCallback(async () => {
    const original = originalSession.current;
    if (!original) return;
    originalSession.current = null;
    accessToken.current = original.accessToken;
    refreshToken.current = original.refreshToken;
    setImpersonating(false);
    try {
      const tokens = await refreshSession(original.refreshToken);
      applySession(tokens);
      await loadUser();
    } catch {
      clearSession('نشست مدیر منقضی شده است. دوباره وارد شوید.');
    }
  }, [applySession, clearSession, loadUser]);

  const reloadUser = useCallback(async () => {
    if (!accessToken.current) return;
    await loadUser();
  }, [loadUser]);

  const updateProfile = useCallback(async (displayName: string) => {
    await updateProfileAction(displayName);
    await loadUser();
  }, [loadUser]);

  const changePassword = useCallback(async (input: ChangePasswordInput) => {
    await changePasswordAction(input);
    // The API revokes every refresh token after a password change.
    clearSession('رمز عبور تغییر کرد. با رمز تازه دوباره وارد شوید.');
  }, [clearSession]);

  const value = useMemo<AuthContextValue>(() => ({
    status,
    user,
    isAuthenticated: status === 'authenticated' && user !== null,
    authError,
    impersonating,
    hasRole: (role) => hasRole(user, role),
    login,
    requestOtp,
    verifyOtp,
    logout,
    startImpersonation,
    endImpersonation,
    reloadUser,
    updateProfile,
    changePassword,
    clearAuthError: () => setAuthError(null)
  }), [
    status,
    user,
    authError,
    impersonating,
    login,
    requestOtp,
    verifyOtp,
    logout,
    startImpersonation,
    endImpersonation,
    reloadUser,
    updateProfile,
    changePassword
  ]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider.');
  return context;
}

export { NO_ACCESS_MESSAGE, canUseBackOffice, canUseWarehouse, hasAnyRole };
