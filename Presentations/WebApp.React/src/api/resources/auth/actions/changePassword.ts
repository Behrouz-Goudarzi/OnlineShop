import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/auth/change-password — changes the password of the signed-in customer. */
export function changePassword(currentPassword: string, newPassword: string): Promise<{ message: string }> {
  return post(`${endpoints.auth}/change-password`, { currentPassword, newPassword }, { auth: true });
}
