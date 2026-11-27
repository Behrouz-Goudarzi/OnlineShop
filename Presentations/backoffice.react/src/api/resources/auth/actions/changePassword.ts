import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface ChangePasswordInput {
  currentPassword: string;
  newPassword: string;
}

/** POST /api/auth/change-password — changes the password and revokes refresh tokens. */
export function changePassword(input: ChangePasswordInput): Promise<void> {
  return post<void>(`${endpoints.auth}/change-password`, input, { auth: true });
}
