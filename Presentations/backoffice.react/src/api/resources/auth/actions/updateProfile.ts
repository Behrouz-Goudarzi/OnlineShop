import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { UpdateProfileResponse } from '../../../types';

/** PUT /api/auth/me — changes the display name of the signed-in user. */
export function updateProfile(displayName: string): Promise<UpdateProfileResponse> {
  return put<UpdateProfileResponse>(`${endpoints.auth}/me`, { displayName }, { auth: true });
}
