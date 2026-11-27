import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TokenResponse } from '../../../types';

/** POST /api/auth/refresh — rotates the refresh token and returns a new session. */
export function refreshSession(refreshToken: string): Promise<TokenResponse> {
  return post<TokenResponse>(`${endpoints.auth}/refresh`, { refreshToken });
}
