import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { configureApiSession, refreshApiSession } from '../api/client';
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
  const sessionGeneration = useRef(0);

  const isCurrentGeneration = useCallback((generation: number) =>
    sessionGeneration.current === generation, []);

  const clearSession = useCallback((generation: number) => {
    if (!isCurrentGeneration(generation)) return false;
    accessToken.current = null;
    refreshToken.current = null;
    writeSession(null);
    setUser(null);
    setStatus('anonymous');
    return true;
  }, [isCurrentGeneration]);

  const beginSessionReplacement = useCallback(() => {
    const generation = ++sessionGeneration.current;
    clearSession(generation);
    return generation;
  }, [clearSession]);

  const applySession = useCallback((tokens: TokenResponse, generation: number) => {
    if (!isCurrentGeneration(generation)) return false;
    accessToken.current = tokens.accessToken;
    refreshToken.current = tokens.refreshToken;
    writeSession({ refreshToken: tokens.refreshToken, expiresAt: tokens.expiresAt });
    return true;
  }, [isCurrentGeneration]);

  const loadUser = useCallback(async (generation: number) => {
    if (!isCurrentGeneration(generation)) return null;
    const me = await getMe();
    if (!isCurrentGeneration(generation)) return null;
    setUser(me);
    setStatus('authenticated');
    return me;
  }, [isCurrentGeneration]);

  const renew = useCallback(async (generation: number): Promise<string | null> => {
    if (!isCurrentGeneration(generation)) return null;
    const currentRefreshToken = refreshToken.current;
    if (!currentRefreshToken) return null;
    try {
      const tokens = await refreshSession(currentRefreshToken);
      if (!isCurrentGeneration(generation)) return null;
      applySession(tokens, generation);
      return tokens.accessToken;
    } catch {
      clearSession(generation);
      return null;
    }
  }, [applySession, clearSession, isCurrentGeneration]);

  // The HTTP layer asks this provider for a token and for a single refresh attempt.
  useEffect(() => {
    configureApiSession({
      getAccessToken: () => accessToken.current,
      getGeneration: () => sessionGeneration.current,
      refresh: renew
    });
  }, [renew]);

  useEffect(() => {
    if (booted.current) return;
    booted.current = true;
    const generation = sessionGeneration.current;
    const persisted = readSession();
    if (!persisted) {
      setStatus('anonymous');
      return;
    }
    refreshToken.current = persisted.refreshToken;
    void (async () => {
      const token = await refreshApiSession(generation);
      if (!token) return;
      try {
        await loadUser(generation);
      } catch {
        clearSession(generation);
      }
    })();
  }, [clearSession, loadUser, renew]);

  const login = useCallback(async (email: string, password: string) => {
    const generation = beginSessionReplacement();
    const tokens = await loginAction({ email, password });
    if (!applySession(tokens, generation)) return;
    await loadUser(generation);
  }, [applySession, beginSessionReplacement, loadUser]);

  const registerAndLogin = useCallback(async (input: RegisterInput) => {
    const generation = beginSessionReplacement();
    await registerAction(input);
    if (!isCurrentGeneration(generation)) return;
    const tokens = await loginAction({ email: input.email, password: input.password });
    if (!applySession(tokens, generation)) return;
    await loadUser(generation);
  }, [applySession, beginSessionReplacement, isCurrentGeneration, loadUser]);

  const requestOtp = useCallback((email: string) => requestOtpAction(email), []);

  const verifyOtp = useCallback(async (email: string, code: string) => {
    const generation = beginSessionReplacement();
    const tokens = await verifyOtpAction(email, code);
    if (!applySession(tokens, generation)) return;
    await loadUser(generation);
  }, [applySession, beginSessionReplacement, loadUser]);

  const logout = useCallback(async () => {
    const current = refreshToken.current;
    const generation = ++sessionGeneration.current;
    clearSession(generation);
    try {
      await logoutAction(current);
    } catch {
      // The local session is already gone; a failed revoke must not block sign out.
    }
  }, [clearSession]);

  const reloadUser = useCallback(async () => {
    if (!accessToken.current) return;
    const generation = sessionGeneration.current;
    await loadUser(generation);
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
