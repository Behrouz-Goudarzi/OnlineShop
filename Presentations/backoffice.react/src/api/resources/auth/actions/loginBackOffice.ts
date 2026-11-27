import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TokenResponse } from '../../../types';

export interface LoginBackOfficeInput {
  email: string;
  password: string;
}

/** POST /api/auth/login/backoffice — exchanges BackOffice credentials for tokens. */
export function loginBackOffice(input: LoginBackOfficeInput): Promise<TokenResponse> {
  return post<TokenResponse>(`${endpoints.auth}/login/backoffice`, input);
}
