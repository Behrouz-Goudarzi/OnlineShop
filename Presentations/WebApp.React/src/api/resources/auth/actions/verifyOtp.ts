import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TokenResponse } from '../../../types';

/** POST /api/auth/otp/verify — completes a one-time-code sign in. */
export function verifyOtp(email: string, code: string): Promise<TokenResponse> {
  return post<TokenResponse>(`${endpoints.auth}/otp/verify`, { email, code });
}
