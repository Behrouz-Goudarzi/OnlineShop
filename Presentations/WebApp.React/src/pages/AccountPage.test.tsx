import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { changePassword } from '../api/resources/auth/actions/changePassword';
import { updateProfile } from '../api/resources/auth/actions/updateProfile';
import { getMyLoyalty } from '../api/resources/loyalty/actions/getMyLoyalty';
import { ApiError } from '../api/errors';
import { AccountPage } from './AccountPage';

const auth = vi.hoisted(() => ({
  user: { id: 'user-test', email: 'user@example.test', name: 'Test User', displayName: 'نام اولیه', roles: [] },
  logout: vi.fn(),
  reloadUser: vi.fn()
}));

vi.mock('../auth/AuthProvider', () => ({ useAuth: () => auth }));
vi.mock('../api/resources/auth/actions/changePassword', () => ({ changePassword: vi.fn() }));
vi.mock('../api/resources/auth/actions/updateProfile', () => ({ updateProfile: vi.fn() }));
vi.mock('../api/resources/loyalty/actions/getMyLoyalty', () => ({ getMyLoyalty: vi.fn() }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

const changePasswordMock = vi.mocked(changePassword);
const updateProfileMock = vi.mocked(updateProfile);
const getMyLoyaltyMock = vi.mocked(getMyLoyalty);

function renderAccount() {
  return render(<MemoryRouter><AccountPage /></MemoryRouter>);
}

describe('AccountPage form isolation', () => {
  beforeEach(() => {
    changePasswordMock.mockReset();
    updateProfileMock.mockReset();
    auth.reloadUser.mockReset().mockResolvedValue(undefined);
    auth.logout.mockReset().mockResolvedValue(undefined);
    getMyLoyaltyMock.mockReset().mockResolvedValue({
      points: 0, tier: 'Bronze', windowSpend: 0, nextTierThreshold: 0, nextTier: null, recent: []
    });
  });

  afterEach(() => cleanup());

  it('keeps password fields when saving the profile fails', async () => {
    updateProfileMock.mockRejectedValueOnce(new Error('profile update failed'));
    renderAccount();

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

    const loyaltySection = document.getElementById('account-loyalty');
    expect(await screen.findByText('امتیاز قابل استفاده')).toBeTruthy();
    expect(loyaltySection?.textContent).toContain('۰');
  });
});
