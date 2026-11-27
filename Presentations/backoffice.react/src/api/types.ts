export interface CurrentUser {
  id: string;
  email: string;
  name: string;
  displayName: string;
  roles: string[];
}

export interface TokenResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
}

export interface OtpChallengeResponse {
  message: string;
  developmentCode?: string | null;
}

export interface UpdateProfileResponse {
  id: string;
  email: string;
  displayName: string;
}

export interface AdminUser {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
}
