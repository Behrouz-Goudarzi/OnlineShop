import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface OtpChallengeResponse {
  message: string;
  developmentCode?: string | null;
}

/** POST /api/auth/otp/request — starts a one-time-code sign in. */
export function requestOtp(email: string): Promise<OtpChallengeResponse> {
  return post<OtpChallengeResponse>(`${endpoints.auth}/otp/request`, { email });
}
