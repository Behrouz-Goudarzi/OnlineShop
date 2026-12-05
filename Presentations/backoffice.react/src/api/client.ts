import { API_BASE_URL } from './config';
import { ApiError } from './errors';

export type HttpMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';

export type QueryValue = string | number | boolean | null | undefined;

export interface RequestOptions {
  method?: HttpMethod;
  body?: unknown;
  formData?: FormData;
  query?: Record<string, QueryValue>;
  headers?: Record<string, string>;
  auth?: boolean;
  idempotencyKey?: string;
  signal?: AbortSignal;
}

interface SessionBridge {
  getAccessToken: () => string | null;
  refresh: () => Promise<string | null>;
  onSessionExpired: () => void;
}

interface SendPolicy {
  refreshOnUnauthorized?: boolean;
  requireAccessToken?: boolean;
  redirect?: RequestRedirect;
}

let session: SessionBridge = {
  getAccessToken: () => null,
  refresh: async () => null,
  onSessionExpired: () => undefined
};

/** Wires the HTTP layer to the auth provider without importing it (avoids a cycle). */
export function configureApiSession(next: SessionBridge): void {
  session = next;
}

let refreshInFlight: Promise<string | null> | null = null;

/** One refresh at a time: parallel 401s must not rotate the refresh token twice. */
function refreshOnce(): Promise<string | null> {
  refreshInFlight ??= session.refresh().finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

function buildUrl(path: string, query?: Record<string, QueryValue>): string {
  const url = new URL(`${API_BASE_URL}/${path.replace(/^\/+/, '')}`);
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value === null || value === undefined || value === '') continue;
    url.searchParams.set(key, String(value));
  }
  return url.toString();
}

function fallbackMessage(status: number): string {
  switch (status) {
    case 400:
      return 'اطلاعات ارسال‌شده معتبر نیست.';
    case 401:
      return 'برای انجام این کار باید دوباره وارد شوید.';
    case 403:
      return 'دسترسی به این بخش برای حساب شما مجاز نیست.';
    case 404:
      return 'موردی با این مشخصات پیدا نشد.';
    case 409:
      return 'این عملیات با وضعیت فعلی مورد هم‌خوانی ندارد.';
    case 422:
      return 'برخی از مقادیر واردشده قابل پذیرش نیستند.';
    case 429:
      return 'تعداد درخواست‌ها بیش از حد مجاز است. کمی بعد دوباره تلاش کنید.';
    default:
      return status >= 500
        ? 'خطایی در سرور رخ داد. دوباره تلاش کنید.'
        : 'درخواست انجام نشد. دوباره تلاش کنید.';
  }
}

async function readProblem(response: Response): Promise<ApiError> {
  const fallback = fallbackMessage(response.status);
  let details: unknown;
  let message = fallback;

  try {
    const text = await response.text();
    if (text) {
      details = JSON.parse(text);
      const problem = details as Record<string, unknown>;
      const errors = problem.errors as Record<string, string[]> | undefined;
      const firstError = errors ? Object.values(errors).flat()[0] : undefined;
      message =
        (typeof problem.detail === 'string' && problem.detail) ||
        (typeof problem.message === 'string' && problem.message) ||
        firstError ||
        (typeof problem.title === 'string' && problem.title) ||
        fallback;
    }
  } catch {
    message = fallback;
  }

  return new ApiError(message, response.status, details);
}

async function send(path: string, options: RequestOptions, retried: boolean, policy: SendPolicy = {}): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json', ...options.headers };
  if (options.body !== undefined && !options.formData) headers['Content-Type'] = 'application/json';
  if (options.auth) {
    const token = session.getAccessToken();
    if (policy.requireAccessToken && !token) throw new ApiError(fallbackMessage(401), 401);
    if (token) headers.Authorization = `Bearer ${token}`;
  }
  if (options.idempotencyKey) headers['Idempotency-Key'] = options.idempotencyKey;

  let response: Response;
  try {
    response = await fetch(buildUrl(path, options.query), {
      method: options.method ?? 'GET',
      headers,
      body: options.formData ?? (options.body === undefined ? undefined : JSON.stringify(options.body)),
      credentials: 'omit',
      referrerPolicy: 'no-referrer',
      ...(policy.redirect ? { redirect: policy.redirect } : {}),
      signal: options.signal
    });
  } catch (cause) {
    if (cause instanceof DOMException && cause.name === 'AbortError') throw cause;
    throw new ApiError('ارتباط با سرور برقرار نشد. اتصال شبکه یا آدرس API را بررسی کنید.', 0);
  }

  if (response.status === 401 && options.auth && policy.refreshOnUnauthorized !== false && !retried) {
    const renewed = await refreshOnce();
    if (renewed) return send(path, options, true, policy);
    session.onSessionExpired();
  }

  return response;
}

async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const response = await send(path, options, false);
  if (!response.ok) throw await readProblem(response);
  if (response.status === 204) return undefined as T;
  const text = await response.text();
  if (!text) return undefined as T;
  return JSON.parse(text) as T;
}

async function requestWithStatus<T>(
  path: string,
  options: RequestOptions = {},
  policy: SendPolicy = {}
): Promise<{ status: number; data: T }> {
  const response = await send(path, options, false, policy);
  if (!response.ok) throw await readProblem(response);
  if (response.status === 204) return { status: response.status, data: undefined as T };
  const text = await response.text();
  if (!text) return { status: response.status, data: undefined as T };
  return { status: response.status, data: JSON.parse(text) as T };
}

export function get<T>(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'GET' });
}

export function post<T>(path: string, body?: unknown, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'POST', body });
}

/** POST variant for callers whose contract must validate the HTTP status with the response body. */
export function postWithStatus<T>(
  path: string,
  body?: unknown,
  options: Omit<RequestOptions, 'method' | 'body'> = {}
): Promise<{ status: number; data: T }> {
  return requestWithStatus<T>(path, { ...options, method: 'POST', body });
}

/** A single authenticated POST with status validation; it never refreshes or follows redirects. */
export function postOnceWithStatus<T>(
  path: string,
  body?: unknown,
  options: Omit<RequestOptions, 'method' | 'body'> = {}
): Promise<{ status: number; data: T }> {
  return requestWithStatus<T>(path, { ...options, method: 'POST', body }, {
    refreshOnUnauthorized: false,
    requireAccessToken: options.auth === true,
    redirect: 'error'
  });
}

/** A single authenticated GET with its successful HTTP status; it never refreshes or resends on 401. */
export function getOnceWithStatus<T>(
  path: string,
  options: Omit<RequestOptions, 'method' | 'body'> = {}
): Promise<{ status: number; data: T }> {
  return requestWithStatus<T>(path, { ...options, method: 'GET' }, {
    refreshOnUnauthorized: false,
    requireAccessToken: options.auth === true,
    redirect: 'error'
  });
}

export function put<T>(path: string, body?: unknown, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'PUT', body });
}

export function patch<T>(path: string, body?: unknown, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'PATCH', body });
}

export function del<T>(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'DELETE' });
}

export function postForm<T>(path: string, formData: FormData, options: Omit<RequestOptions, 'method' | 'body' | 'formData'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'POST', formData });
}

/** Downloads a binary resource with the same auth and single-flight refresh. */
export async function downloadFile(
  path: string,
  accept: string,
  options: Omit<RequestOptions, 'method' | 'body'> = {}
): Promise<Blob> {
  const response = await send(path, { ...options, method: 'GET', headers: { Accept: accept } }, false);
  if (!response.ok) throw await readProblem(response);
  return response.blob();
}

/** Downloads an invoice PDF. */
export function download(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<Blob> {
  return downloadFile(path, 'application/pdf', options);
}
