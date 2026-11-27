import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TokenResponse } from '../../../types';

/** POST /api/auth/otp/verify/backoffice — completes a BackOffice one-time-code sign in. */
export function verifyOtpBackOffice(email: string, code: string): Promise<TokenResponse> {
  return post<TokenResponse>(`${endpoints.auth}/otp/verify/backoffice`, { email, code });
}
