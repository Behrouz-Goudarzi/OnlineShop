import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { useEffect, useState } from 'react';
import { AuthProvider, useAuth } from '../auth/AuthProvider';
import type { CurrentUser } from '../api/types';
import { changePassword } from '../api/resources/auth/actions/changePassword';
import { getMe } from '../api/resources/auth/actions/getMe';
import { login } from '../api/resources/auth/actions/login';
import { updateProfile } from '../api/resources/auth/actions/updateProfile';
import { getMyLoyalty } from '../api/resources/loyalty/actions/getMyLoyalty';
import { ApiError } from '../api/errors';
import { AccountPage } from './AccountPage';

vi.mock('../api/resources/auth/actions/getMe', () => ({ getMe: vi.fn() }));
vi.mock('../api/resources/auth/actions/login', () => ({ login: vi.fn() }));
vi.mock('../auth/tokenStorage', () => ({ readSession: () => null, writeSession: vi.fn() }));
vi.mock('../api/resources/auth/actions/changePassword', () => ({ changePassword: vi.fn() }));
vi.mock('../api/resources/auth/actions/updateProfile', () => ({ updateProfile: vi.fn() }));
vi.mock('../api/resources/loyalty/actions/getMyLoyalty', () => ({ getMyLoyalty: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

const changePasswordMock = vi.mocked(changePassword);
const updateProfileMock = vi.mocked(updateProfile);
const getMyLoyaltyMock = vi.mocked(getMyLoyalty);
const loginMock = vi.mocked(login);
const getMeMock = vi.mocked(getMe);

const profileA: CurrentUser = {
  id: 'user-a', email: 'a@example.test', name: 'Account A', displayName: 'Profile A Name', roles: []
};

function AccountHarness() {
  const { user, login: signIn } = useAuth();
  const [hasLoadedAccount, setHasLoadedAccount] = useState(false);
  useEffect(() => {
    if (user) setHasLoadedAccount(true);
  }, [user]);

  return <>
    <button type="button" onClick={() => void signIn('a@example.test', 'fake-password')}>Sign in A</button>
    <button type="button" onClick={() => void signIn('b@example.test', 'fake-password')}>Sign in B</button>
    {hasLoadedAccount ? <AccountPage /> : null}
  </>;
}

function renderAccount() {
  return render(<AuthProvider><MemoryRouter><AccountHarness /></MemoryRouter></AuthProvider>);
}

async function signInAsA() {
  fireEvent.click(screen.getByRole('button', { name: 'Sign in A' }));
  await screen.findByDisplayValue(profileA.displayName);
}

describe('AccountPage form isolation', () => {
  beforeEach(() => {
    changePasswordMock.mockReset();
    updateProfileMock.mockReset();
    loginMock.mockReset().mockResolvedValue({ accessToken: 'fake-access', refreshToken: 'fake-refresh', expiresAt: '2099-01-01T00:00:00Z' });
    getMeMock.mockReset().mockResolvedValue(profileA);
    getMyLoyaltyMock.mockReset().mockResolvedValue({
      points: 0, tier: 'Bronze', windowSpend: 0, nextTierThreshold: 0, nextTier: null, recent: []
    });
  });

  afterEach(() => cleanup());

  it('keeps password fields when saving the profile fails', async () => {
    updateProfileMock.mockRejectedValueOnce(new Error('profile update failed'));
    renderAccount();
    await signInAsA();

    fireEvent.change(screen.getByLabelText('رمز فعلی'), { target: { value: 'current-test-password' } });
    fireEvent.change(screen.getByLabelText('رمز جدید'), { target: { value: 'new-test-password' } });
    fireEvent.change(screen.getByLabelText('نام نمایشی'), { target: { value: 'نام تازه' } });
    fireEvent.click(screen.getByRole('button', { name: 'ذخیره تغییرات' }));

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect((screen.getByLabelText('رمز فعلی') as HTMLInputElement).value).toBe('current-test-password');
    expect((screen.getByLabelText('رمز جدید') as HTMLInputElement).value).toBe('new-test-password');
  });

  it('keeps an unsaved profile edit when changing the password fails', async () => {
    changePasswordMock.mockRejectedValueOnce(new Error('password change failed'));
    renderAccount();
    await signInAsA();

    const displayNameField = screen.getByLabelText('نام نمایشی') as HTMLInputElement;
    fireEvent.change(displayNameField, { target: { value: 'ویرایش ذخیره‌نشده' } });
    fireEvent.change(screen.getByLabelText('رمز فعلی'), { target: { value: 'current-test-password' } });
    fireEvent.change(screen.getByLabelText('رمز جدید'), { target: { value: 'new-test-password' } });
    fireEvent.click(screen.getByRole('button', { name: 'تغییر رمز' }));

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(displayNameField.value).toBe('ویرایش ذخیره‌نشده');
  });

  it('associates the existing current-password mismatch with the current-password input', async () => {
    changePasswordMock.mockRejectedValueOnce(new ApiError('رمز فعلی نادرست است.', 400, {
      errors: { PasswordMismatch: ['رمز فعلی نادرست است.'] }
    }));
    renderAccount();
    await signInAsA();

    fireEvent.change(screen.getByLabelText('رمز فعلی'), { target: { value: 'wrong-test-password' } });
    fireEvent.change(screen.getByLabelText('رمز جدید'), { target: { value: 'new-test-password' } });
    fireEvent.click(screen.getByRole('button', { name: 'تغییر رمز' }));

    const currentPasswordField = await screen.findByLabelText('رمز فعلی');
    const currentPasswordError = await screen.findByText('رمز فعلی نادرست است.');
    expect(currentPasswordField.getAttribute('aria-describedby')).toBe(currentPasswordError.id);
    expect(currentPasswordField.getAttribute('aria-invalid')).toBe('true');
  });

  it('does not present a failed loyalty request as zero points', async () => {
    getMyLoyaltyMock.mockRejectedValueOnce(new Error('loyalty unavailable'));
    renderAccount();
    await signInAsA();

    const loyaltySection = document.getElementById('account-loyalty');
    expect(await screen.findByText('loyalty unavailable')).toBeTruthy();
    expect(loyaltySection?.textContent).not.toContain('امتیاز قابل استفاده');
    expect(loyaltySection?.textContent).not.toContain('۰');
  });

  it('shows zero points when the successful loyalty response reports zero', async () => {
    getMyLoyaltyMock.mockResolvedValueOnce({
      points: 0, tier: 'Bronze', windowSpend: 0, nextTierThreshold: 0, nextTier: null, recent: []
    });
    renderAccount();
    await signInAsA();

    const loyaltySection = document.getElementById('account-loyalty');
    expect(await screen.findByText('امتیاز قابل استفاده')).toBeTruthy();
    expect(loyaltySection?.textContent).toContain('۰');
  });

  it('clears account A profile fields while account B is loading', async () => {
    let resolveProfileB!: (user: CurrentUser) => void;
    const profileBRequest = new Promise<CurrentUser>((resolve) => { resolveProfileB = resolve; });
    getMeMock.mockResolvedValueOnce(profileA).mockReturnValueOnce(profileBRequest);
    renderAccount();
    await signInAsA();

    const profileSection = document.getElementById('account-profile');
    expect((screen.getByLabelText('نام نمایشی') as HTMLInputElement).value).toBe(profileA.displayName);

    fireEvent.click(screen.getByRole('button', { name: 'Sign in B' }));
    await waitFor(() => expect(getMeMock).toHaveBeenCalledTimes(2));

    expect(profileSection?.textContent).not.toContain(profileA.displayName);
    expect(Array.from(profileSection?.querySelectorAll('input') ?? []).map((input) => input.value)).not.toContain(profileA.displayName);

    const profileB: CurrentUser = {
      id: 'user-b', email: 'b@example.test', name: 'Account B', displayName: 'Profile B Name', roles: []
    };
    await act(async () => { resolveProfileB(profileB); await profileBRequest; });

    expect(await screen.findByDisplayValue(profileB.displayName)).toBeTruthy();
  });
});
