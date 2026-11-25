import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { CurrentUser } from '../../../types';

/** GET /api/auth/me — the authenticated profile and its roles. */
export function getMe(signal?: AbortSignal): Promise<CurrentUser> {
  return get<CurrentUser>(`${endpoints.auth}/me`, { auth: true, signal });
}
