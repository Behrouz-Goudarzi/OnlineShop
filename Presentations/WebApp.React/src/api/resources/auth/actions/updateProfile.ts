import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/auth/me — changes the display name of the signed-in customer. */
export function updateProfile(displayName: string): Promise<{ id: string; email: string; displayName: string }> {
  return put(`${endpoints.auth}/me`, { displayName }, { auth: true });
}
