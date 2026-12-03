import { API_BASE_URL } from './config';
import { ApiError } from './errors';

export type HttpMethod = 'GET' | 'POST' | 'PUT' | 'DELETE';

export type QueryValue = string | number | boolean | null | undefined;

export interface RequestOptions {
  method?: HttpMethod;
  body?: unknown;
  query?: Record<string, QueryValue>;
  headers?: Record<string, string>;
  /** Attach the bearer token and retry once after a refresh when the API answers 401. */
  auth?: boolean;
  /** Sent as X-Cart-Id so an anonymous visitor keeps the same server-side cart. */
  cartId?: string;
  idempotencyKey?: string;
  signal?: AbortSignal;
}

interface SessionBridge {
  getAccessToken: () => string | null;
  getGeneration: () => number;
  refresh: (generation: number) => Promise<string | null>;
}

let session: SessionBridge = { getAccessToken: () => null, getGeneration: () => 0, refresh: async () => null };

/** Wires the HTTP layer to the auth provider without importing it (avoids a cycle). */
export function configureApiSession(next: SessionBridge): void {
  session = next;
}

let refreshInFlight: { generation: number; promise: Promise<string | null> } | null = null;

/** One refresh at a time: parallel 401s must not rotate the refresh token twice. */
function refreshOnce(generation: number): Promise<string | null> {
  if (session.getGeneration() !== generation) return Promise.resolve(null);
  if (refreshInFlight?.generation === generation) return refreshInFlight.promise;

  const promise = session.refresh(generation).finally(() => {
    // A prior generation may finish after a newer refresh has replaced this flight.
    if (refreshInFlight?.promise === promise) refreshInFlight = null;
  });
  refreshInFlight = { generation, promise };
  return promise;
}

/** Starts or joins the generation-scoped refresh used by authenticated requests. */
export function refreshApiSession(generation: number): Promise<string | null> {
  return refreshOnce(generation);
}

function buildUrl(path: string, query?: Record<string, QueryValue>): string {
  const url = new URL(`${API_BASE_URL}/${path.replace(/^\/+/, '')}`);
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value === null || value === undefined || value === '') continue;
    url.searchParams.set(key, String(value));
  }
  return url.toString();
}

async function readProblem(response: Response): Promise<ApiError> {
  const fallback = response.status === 401
    ? 'برای انجام این کار باید وارد حساب خود شوید.'
    : response.status === 403
      ? 'دسترسی به این بخش برای حساب شما مجاز نیست.'
      : response.status === 404
        ? 'موردی با این مشخصات پیدا نشد.'
        : response.status === 429
          ? 'تعداد درخواست‌ها بیش از حد مجاز است. کمی بعد دوباره تلاش کنید.'
        : 'درخواست انجام نشد. دوباره تلاش کنید.';

  let details: unknown;
  let message = fallback;
  try {
    const text = await response.text();
    if (text) {
      details = JSON.parse(text);
      const problem = details as Record<string, unknown>;
      const errors = problem.errors as Record<string, string[]> | undefined;
      const firstError = errors ? Object.values(errors).flat()[0] : undefined;
      message = (problem.detail as string) || (problem.message as string) || firstError || (problem.title as string) || fallback;
    }
  } catch {
    message = fallback;
  }
  return new ApiError(message, response.status, details);
}

async function send(path: string, options: RequestOptions, retried: boolean,
  requestGeneration?: number): Promise<Response> {
  const generation = options.auth ? requestGeneration ?? session.getGeneration() : undefined;
  const headers: Record<string, string> = { Accept: 'application/json', ...options.headers };
  if (options.body !== undefined) headers['Content-Type'] = 'application/json';
  if (options.auth) {
    const token = session.getAccessToken();
    if (token) headers.Authorization = `Bearer ${token}`;
  }
  if (options.cartId) headers['X-Cart-Id'] = options.cartId;
  if (options.idempotencyKey) headers['Idempotency-Key'] = options.idempotencyKey;

  const response = await fetch(buildUrl(path, options.query), {
    method: options.method ?? 'GET',
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
    credentials: 'omit',
    referrerPolicy: 'no-referrer',
    signal: options.signal
  });

  if (response.status === 401 && options.auth && !retried && generation !== undefined
    && session.getGeneration() === generation) {
    const renewed = await refreshOnce(generation);
    if (renewed && session.getGeneration() === generation)
      return send(path, options, true, generation);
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

/** GET helper used by every query action. */
export function get<T>(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'GET' });
}

/** POST helper used by every command action. */
export function post<T>(path: string, body?: unknown, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'POST', body });
}

/** PUT helper used by every update action. */
export function put<T>(path: string, body?: unknown, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'PUT', body });
}

/** DELETE helper used by every removal action. */
export function del<T>(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<T> {
  return request<T>(path, { ...options, method: 'DELETE' });
}

/** Downloads a binary resource (an invoice PDF) with the same auth and single-flight refresh. */
export async function download(path: string, options: Omit<RequestOptions, 'method' | 'body'> = {}): Promise<Blob> {
  const response = await send(path, { ...options, method: 'GET', headers: { Accept: 'application/pdf' } }, false);
  if (!response.ok) throw await readProblem(response);
  return response.blob();
}

export { request };
