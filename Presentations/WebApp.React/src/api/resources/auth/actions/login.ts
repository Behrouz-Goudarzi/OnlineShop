import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { TokenResponse } from '../../../types';

export interface LoginInput {
  email: string;
  password: string;
}

/** POST /api/auth/login — exchanges credentials for an access and refresh token. */
export function login(input: LoginInput): Promise<TokenResponse> {
  return post<TokenResponse>(`${endpoints.auth}/login`, input);
}
