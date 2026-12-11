import { API_BASE_URL } from '../api/config';

/** Resolve API media paths against the API origin while preserving absolute upload URLs. */
export function mediaUrl(url?: string | null): string | undefined {
  const value = url?.trim();
  if (!value) return undefined;
  if (/^https?:\/\//i.test(value)) return value;
  return `${API_BASE_URL}/${value.replace(/^\/+/, '')}`;
}
