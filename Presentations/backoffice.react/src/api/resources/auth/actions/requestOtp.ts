import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { OtpChallengeResponse } from '../../../types';

/** POST /api/auth/otp/request — starts a one-time-code sign in. */
export function requestOtp(email: string): Promise<OtpChallengeResponse> {
  return post<OtpChallengeResponse>(`${endpoints.auth}/otp/request`, { email });
}
