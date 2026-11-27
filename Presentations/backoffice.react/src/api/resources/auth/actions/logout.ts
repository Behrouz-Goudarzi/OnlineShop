import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/auth/logout — revokes the presented refresh token. */
export function logout(refreshToken: string | null): Promise<void> {
  return post<void>(`${endpoints.auth}/logout`, { refreshToken: refreshToken ?? '' });
}
