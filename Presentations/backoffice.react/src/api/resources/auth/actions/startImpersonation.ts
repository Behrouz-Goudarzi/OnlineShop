import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface ImpersonationSession {
  accessToken: string;
  expiresAt: string;
  impersonatedUserId: string;
  impersonatedEmail: string;
  readOnly: true;
}

export function startImpersonation(userId: string): Promise<ImpersonationSession> {
  return post<ImpersonationSession>(`${endpoints.impersonate}/${userId}`, {}, { auth: true });
}
