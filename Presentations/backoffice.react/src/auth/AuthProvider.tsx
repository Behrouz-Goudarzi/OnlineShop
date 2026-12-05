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

export interface ReceiptLookupSession {
  readonly status: Status;
  readonly sessionIdentity: string | null;
  readonly operatorId: string | null;
  readonly impersonating: boolean;
}

const nonzeroUuidPattern = /^(?!0{8}-0{4}-0{4}-0{4}-0{12}$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function isNonzeroUuid(value: unknown): value is string {
  return typeof value === 'string' && nonzeroUuidPattern.test(value);
}

function createSessionIdentity(): string | null {
  try {
    const identity = globalThis.crypto?.randomUUID?.();
    return isNonzeroUuid(identity) ? identity : null;
  } catch {
    return null;
  }
}

const NO_ACCESS_MESSAGE = 'این حساب اجازهٔ ورود به پنل مدیریت را ندارد.';
const SESSION_EXPIRED_MESSAGE = 'نشست شما منقضی شده است. دوباره وارد شوید.';
const INACTIVE_PROVIDER_MESSAGE = 'The auth provider is no longer active.';

interface AuthContextValue {
  status: Status;
  user: CurrentUser | null;
  isAuthenticated: boolean;
  authError: string | null;
  impersonating: boolean;
  getReceiptLookupSession: () => ReceiptLookupSession;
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
  const [receiptLookupRevision, setReceiptLookupRevision] = useState(0);
  const accessToken = useRef<string | null>(null);
  const refreshToken = useRef<string | null>(null);
  const originalSession = useRef<{ accessToken: string; refreshToken: string; user: CurrentUser } | null>(null);
  const authGeneration = useRef(0);
  const receiptLookupSession = useRef<ReceiptLookupSession>({
    status: 'loading', sessionIdentity: null, operatorId: null, impersonating: false
  });
  const providerMounted = useRef(false);
  const booted = useRef(false);

  const getReceiptLookupSession = useCallback((): ReceiptLookupSession =>
    Object.freeze(providerMounted.current
      ? { ...receiptLookupSession.current }
      : { status: 'loading', sessionIdentity: null, operatorId: null, impersonating: false }), []);

  const invalidateReceiptLookupSession = useCallback((nextStatus: Status, nextImpersonating = false) => {
    authGeneration.current += 1;
    const nextSession = Object.freeze({
      status: nextStatus,
      sessionIdentity: null,
      operatorId: null,
      impersonating: nextImpersonating
    });
    const currentSession = receiptLookupSession.current;
    if (currentSession.status !== nextSession.status
        || currentSession.sessionIdentity !== nextSession.sessionIdentity
        || currentSession.operatorId !== nextSession.operatorId
        || currentSession.impersonating !== nextSession.impersonating) {
      receiptLookupSession.current = nextSession;
      setReceiptLookupRevision((revision) => revision + 1);
    } else {
      receiptLookupSession.current = nextSession;
    }
    return authGeneration.current;
  }, []);

  const establishReceiptLookupSession = useCallback((nextUser: CurrentUser, isImpersonating = false) => {
    const current = receiptLookupSession.current;
    const remainsImpersonating = isImpersonating || current.impersonating;
    const validOperator = !remainsImpersonating && isNonzeroUuid(nextUser.id);
    if (validOperator
        && current.status === 'authenticated'
        && !current.impersonating
        && current.sessionIdentity !== null
        && current.operatorId?.toLowerCase() === nextUser.id.toLowerCase())
      return;

    const nextSession = Object.freeze({
      status: 'authenticated',
      sessionIdentity: validOperator ? createSessionIdentity() : null,
      operatorId: validOperator ? nextUser.id : null,
      impersonating: remainsImpersonating
    });
    const sessionChanged = current.status !== nextSession.status
        || current.sessionIdentity !== nextSession.sessionIdentity
        || current.operatorId !== nextSession.operatorId
        || current.impersonating !== nextSession.impersonating;
    receiptLookupSession.current = nextSession;
    if (sessionChanged) setReceiptLookupRevision((revision) => revision + 1);
  }, []);

  const clearSession = useCallback((reason?: string, expectedGeneration?: number) => {
    if (!providerMounted.current
        || (expectedGeneration !== undefined && authGeneration.current !== expectedGeneration)) return;
    invalidateReceiptLookupSession('anonymous');
    accessToken.current = null;
    refreshToken.current = null;
    originalSession.current = null;
    writeSession(null);
    setUser(null);
    setStatus('anonymous');
    setImpersonating(false);
    void clearPrivateBrowserData().catch(() => undefined);
    if (reason) setAuthError(reason);
  }, [invalidateReceiptLookupSession]);

  const beginAuthentication = useCallback(() => {
    const generation = invalidateReceiptLookupSession('loading');
    accessToken.current = null;
    refreshToken.current = null;
    originalSession.current = null;
    writeSession(null);
    setUser(null);
    setStatus('loading');
    setAuthError(null);
    setImpersonating(false);
    void clearPrivateBrowserData().catch(() => undefined);
    return generation;
  }, [invalidateReceiptLookupSession]);

  const applySession = useCallback((tokens: TokenResponse): boolean => {
    if (!providerMounted.current) return false;
    accessToken.current = tokens.accessToken;
    refreshToken.current = tokens.refreshToken;
    writeSession({ refreshToken: tokens.refreshToken, expiresAt: tokens.expiresAt });
    return true;
  }, []);

  const loadUser = useCallback(async (expectedGeneration = authGeneration.current): Promise<CurrentUser | undefined> => {
    if (!providerMounted.current || authGeneration.current !== expectedGeneration) return undefined;
    let me: CurrentUser;
    try {
      me = await getMe();
    } catch (error) {
      if (!providerMounted.current || authGeneration.current !== expectedGeneration) return undefined;
      throw error;
    }
    if (!providerMounted.current || authGeneration.current !== expectedGeneration) return undefined;
    if (!canAccessOperationalPanel(me)) {
      clearSession(NO_ACCESS_MESSAGE, expectedGeneration);
      throw new Error(NO_ACCESS_MESSAGE);
    }
    establishReceiptLookupSession(me);
    setUser(me);
    setStatus('authenticated');
    setAuthError(null);
    return me;
  }, [clearSession, establishReceiptLookupSession]);

  const renew = useCallback(async (): Promise<string | null> => {
    if (!providerMounted.current) return null;
    const expectedGeneration = authGeneration.current;
    const tokenAtStart = refreshToken.current;
    if (!tokenAtStart) {
      if (authGeneration.current === expectedGeneration) clearSession(SESSION_EXPIRED_MESSAGE);
      return null;
    }
    try {
      const tokens = await refreshSession(tokenAtStart);
      if (!providerMounted.current
          || authGeneration.current !== expectedGeneration
          || refreshToken.current !== tokenAtStart) return null;
      if (!applySession(tokens)) return null;
      return tokens.accessToken;
    } catch {
      if (!providerMounted.current
          || authGeneration.current !== expectedGeneration
          || refreshToken.current !== tokenAtStart) return null;
      clearSession(SESSION_EXPIRED_MESSAGE);
      return null;
    }
  }, [applySession, clearSession]);

  useEffect(() => {
    providerMounted.current = true;
    return () => {
      providerMounted.current = false;
      receiptLookupSession.current = Object.freeze({
        status: 'loading', sessionIdentity: null, operatorId: null, impersonating: false
      });
    };
  }, []);

  useEffect(() => {
    configureApiSession({
      getAccessToken: () => providerMounted.current ? accessToken.current : null,
      refresh: renew,
      // renew handles current-session expiry; this callback has no generation context.
      onSessionExpired: () => undefined
    });
  }, [clearSession, renew]);

  useEffect(() => {
    if (booted.current) return;
    booted.current = true;
    const persisted = readSession();
    if (!persisted) {
      receiptLookupSession.current = Object.freeze({
        status: 'anonymous', sessionIdentity: null, operatorId: null, impersonating: false
      });
      setStatus('anonymous');
      return;
    }
    refreshToken.current = persisted.refreshToken;
    const generation = authGeneration.current;
    void (async () => {
      const token = await renew();
      if (!token || authGeneration.current !== generation) return;
      try {
        await loadUser(generation);
      } catch {
        clearSession(NO_ACCESS_MESSAGE, generation);
      }
    })();
  }, [clearSession, loadUser, renew]);

  const login = useCallback(async (email: string, password: string) => {
    if (!providerMounted.current) throw new Error(INACTIVE_PROVIDER_MESSAGE);
    const generation = beginAuthentication();
    try {
      const tokens = await loginBackOffice({ email, password });
      if (!providerMounted.current || authGeneration.current !== generation)
        throw new Error('The sign-in attempt was superseded.');
      if (!applySession(tokens)) throw new Error('The sign-in attempt was superseded.');
      const me = await loadUser(generation);
      if (!me) throw new Error('The sign-in attempt was superseded.');
      return me;
    } catch (error) {
      clearSession(undefined, generation);
      throw error;
    }
  }, [applySession, beginAuthentication, clearSession, loadUser]);

  const requestOtp = useCallback((email: string) => {
    if (!providerMounted.current) return Promise.reject(new Error(INACTIVE_PROVIDER_MESSAGE));
    return requestOtpAction(email);
  }, []);

  const verifyOtp = useCallback(async (email: string, code: string) => {
    if (!providerMounted.current) throw new Error(INACTIVE_PROVIDER_MESSAGE);
    const generation = beginAuthentication();
    try {
      const tokens = await verifyOtpBackOffice(email, code);
      if (!providerMounted.current || authGeneration.current !== generation)
        throw new Error('The sign-in attempt was superseded.');
      if (!applySession(tokens)) throw new Error('The sign-in attempt was superseded.');
      const me = await loadUser(generation);
      if (!me) throw new Error('The sign-in attempt was superseded.');
      return me;
    } catch (error) {
      clearSession(undefined, generation);
      throw error;
    }
  }, [applySession, beginAuthentication, clearSession, loadUser]);

  const logout = useCallback(async () => {
    if (!providerMounted.current) return;
    const current = originalSession.current?.refreshToken ?? refreshToken.current;
    clearSession();
    try {
      await logoutAction(current);
    } catch {
      // The local session is already gone; a failed revoke must not block sign out.
    }
  }, [clearSession]);

  const startImpersonation = useCallback(async (userId: string) => {
    if (!providerMounted.current) throw new Error(INACTIVE_PROVIDER_MESSAGE);
    if (!user || !hasRole(user, 'Admin')) throw new Error('فقط مدیر سامانه می‌تواند مشاهدهٔ نمایشی را آغاز کند.');
    if (originalSession.current) throw new Error('یک نشست مشاهدهٔ نمایشی از قبل فعال است.');
    if (!accessToken.current || !refreshToken.current) throw new Error('نشست مدیر برای این عملیات معتبر نیست.');

    const generation = invalidateReceiptLookupSession('authenticated', true);
    const startingSession = { accessToken: accessToken.current, refreshToken: refreshToken.current, user };
    setImpersonating(true);
    try {
      const temporary = await startImpersonationAction(userId);
      if (!providerMounted.current || authGeneration.current !== generation)
        throw new Error('The impersonation attempt was superseded.');
      const previousSession = {
        accessToken: accessToken.current ?? startingSession.accessToken,
        refreshToken: refreshToken.current ?? startingSession.refreshToken,
        user
      };
      originalSession.current = previousSession;
      accessToken.current = temporary.accessToken;
      refreshToken.current = null;
      const impersonatedUser = await getMe();
      if (!providerMounted.current || authGeneration.current !== generation)
        throw new Error('The impersonation attempt was superseded.');
      setUser(impersonatedUser);
      setImpersonating(true);
      setAuthError(null);
      setStatus('authenticated');
    } catch (cause) {
      if (providerMounted.current && authGeneration.current === generation) {
        const previousSession = originalSession.current ?? {
          accessToken: accessToken.current ?? startingSession.accessToken,
          refreshToken: refreshToken.current ?? startingSession.refreshToken,
          user
        };
        accessToken.current = previousSession.accessToken;
        refreshToken.current = previousSession.refreshToken;
        originalSession.current = null;
        invalidateReceiptLookupSession('loading');
        establishReceiptLookupSession(user);
        setUser(user);
        setStatus('authenticated');
        setImpersonating(false);
      }
      throw cause;
    }
  }, [establishReceiptLookupSession, invalidateReceiptLookupSession, user]);

  const endImpersonation = useCallback(async () => {
    if (!providerMounted.current) return;
    const original = originalSession.current;
    if (!original) return;
    const generation = invalidateReceiptLookupSession('loading');
    originalSession.current = null;
    accessToken.current = original.accessToken;
    refreshToken.current = original.refreshToken;
    setImpersonating(false);
    setStatus('loading');
    try {
      const tokens = await refreshSession(original.refreshToken);
      if (!providerMounted.current || authGeneration.current !== generation) return;
      if (!applySession(tokens)) return;
      await loadUser(generation);
    } catch {
      if (!providerMounted.current || authGeneration.current !== generation) return;
      clearSession('نشست مدیر منقضی شده است. دوباره وارد شوید.');
    }
  }, [applySession, clearSession, invalidateReceiptLookupSession, loadUser]);

  const reloadUser = useCallback(async () => {
    if (!providerMounted.current || !accessToken.current) return;
    const generation = authGeneration.current;
    await loadUser(generation);
  }, [loadUser]);

  const updateProfile = useCallback(async (displayName: string) => {
    if (!providerMounted.current) return;
    const generation = authGeneration.current;
    await updateProfileAction(displayName);
    if (!providerMounted.current || authGeneration.current !== generation) return;
    await loadUser(generation);
  }, [loadUser]);

  const changePassword = useCallback(async (input: ChangePasswordInput) => {
    if (!providerMounted.current) return;
    const generation = authGeneration.current;
    await changePasswordAction(input);
    if (!providerMounted.current || authGeneration.current !== generation) return;
    // The API revokes every refresh token after a password change.
    clearSession('رمز عبور تغییر کرد. با رمز تازه دوباره وارد شوید.');
  }, [clearSession]);

  const clearAuthError = useCallback(() => {
    if (providerMounted.current) setAuthError(null);
  }, []);

  const value = useMemo<AuthContextValue>(() => ({
    status,
    user,
    isAuthenticated: status === 'authenticated' && user !== null,
    authError,
    impersonating,
    getReceiptLookupSession,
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
    clearAuthError
  }), [
    status,
    user,
    authError,
    impersonating,
    receiptLookupRevision,
    getReceiptLookupSession,
    login,
    requestOtp,
    verifyOtp,
    logout,
    startImpersonation,
    endImpersonation,
    reloadUser,
    updateProfile,
    changePassword,
    clearAuthError
  ]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside AuthProvider.');
  return context;
}

export { NO_ACCESS_MESSAGE, canUseBackOffice, canUseWarehouse, hasAnyRole };
