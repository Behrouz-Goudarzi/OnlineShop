import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { configureApiSession } from '../api/client';
import type { CurrentUser, TokenResponse } from '../api/types';
import { getMe } from '../api/resources/auth/actions/getMe';
import { login as loginAction } from '../api/resources/auth/actions/login';
import { logout as logoutAction } from '../api/resources/auth/actions/logout';
import { refreshSession } from '../api/resources/auth/actions/refresh';
import { register as registerAction, type RegisterInput } from '../api/resources/auth/actions/register';
import { requestOtp as requestOtpAction, type OtpChallengeResponse } from '../api/resources/auth/actions/requestOtp';
import { verifyOtp as verifyOtpAction } from '../api/resources/auth/actions/verifyOtp';
import { readSession, writeSession } from './tokenStorage';
import { hasRole, type Role } from './permissions';

type Status = 'loading' | 'anonymous' | 'authenticated';

interface AuthContextValue {
  status: Status;
  user: CurrentUser | null;
  isAuthenticated: boolean;
  hasRole: (role: Role | string) => boolean;
  login: (email: string, password: string) => Promise<void>;
  registerAndLogin: (input: RegisterInput) => Promise<void>;
  requestOtp: (email: string) => Promise<OtpChallengeResponse>;
  verifyOtp: (email: string, code: string) => Promise<void>;
  logout: () => Promise<void>;
  reloadUser: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<Status>('loading');
  const [user, setUser] = useState<CurrentUser | null>(null);
  const accessToken = useRef<string | null>(null);
  const refreshToken = useRef<string | null>(null);
  const booted = useRef(false);

  const clearSession = useCallback(() => {
    accessToken.current = null;
    refreshToken.current = null;
    writeSession(null);
    setUser(null);
    setStatus('anonymous');
  }, []);

  const applySession = useCallback((tokens: TokenResponse) => {
    accessToken.current = tokens.accessToken;
    refreshToken.current = tokens.refreshToken;
    writeSession({ refreshToken: tokens.refreshToken, expiresAt: tokens.expiresAt });
  }, []);

  const loadUser = useCallback(async () => {
    const me = await getMe();
    setUser(me);
    setStatus('authenticated');
    return me;
  }, []);

  const renew = useCallback(async (): Promise<string | null> => {
    if (!refreshToken.current) return null;
    try {
      const tokens = await refreshSession(refreshToken.current);
      applySession(tokens);
      return tokens.accessToken;
    } catch {
      clearSession();
      return null;
    }
  }, [applySession, clearSession]);

  // The HTTP layer asks this provider for a token and for a single refresh attempt.
  useEffect(() => {
    configureApiSession({ getAccessToken: () => accessToken.current, refresh: renew });
  }, [renew]);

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
        clearSession();
      }
    })();
  }, [clearSession, loadUser, renew]);

  const login = useCallback(async (email: string, password: string) => {
    const tokens = await loginAction({ email, password });
    applySession(tokens);
    await loadUser();
  }, [applySession, loadUser]);

  const registerAndLogin = useCallback(async (input: RegisterInput) => {
    await registerAction(input);
    await login(input.email, input.password);
  }, [login]);

  const requestOtp = useCallback((email: string) => requestOtpAction(email), []);

  const verifyOtp = useCallback(async (email: string, code: string) => {
    const tokens = await verifyOtpAction(email, code);
    applySession(tokens);
    await loadUser();
  }, [applySession, loadUser]);

  const logout = useCallback(async () => {
    const current = refreshToken.current;
    clearSession();
    try {
      await logoutAction(current);
    } catch {
      // The local session is already gone; a failed revoke must not block sign out.
    }
  }, [clearSession]);

  const reloadUser = useCallback(async () => {
    if (!accessToken.current) return;
    await loadUser();
  }, [loadUser]);

  const value = useMemo<AuthContextValue>(() => ({
    status,
    user,
    isAuthenticated: status === 'authenticated' && user !== null,
    hasRole: (role) => hasRole(user, role),
    login,
    registerAndLogin,
    requestOtp,
    verifyOtp,
    logout,
    reloadUser
  }), [status, user, login, registerAndLogin, requestOtp, verifyOtp, logout, reloadUser]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider.');
  return context;
}
