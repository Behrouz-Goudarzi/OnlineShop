import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { RegisterResponse } from '../../../types';

export interface RegisterInput {
  email: string;
  password: string;
  displayName: string;
}

/** POST /api/auth/register — creates a customer account. */
export function register(input: RegisterInput): Promise<RegisterResponse> {
  return post<RegisterResponse>(`${endpoints.auth}/register`, input);
}
