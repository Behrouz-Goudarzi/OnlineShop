import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AdminUser } from '../../../types';

/** GET /api/users — real users returned by the BackOffice policy. */
export function listUsers(signal?: AbortSignal): Promise<AdminUser[]> {
  return get<AdminUser[]>(endpoints.users, { auth: true, signal });
}
