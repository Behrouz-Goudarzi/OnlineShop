import { describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { listPrivacyCustomers } from '../../api/resources/privacy/actions/listPrivacyCustomers';
import { CustomersPage } from './CustomersPage';

vi.mock('../../api/resources/privacy/actions/listPrivacyCustomers', () => ({ listPrivacyCustomers: vi.fn() }));
vi.mock('../../components/ui/ToastProvider', () => ({ useToast: () => ({ notify: vi.fn() }) }));
vi.mock('../../auth/AuthProvider', () => ({ useAuth: () => ({ user: { roles: ['BackOffice'] }, startImpersonation: vi.fn() }) }));

const listPrivacyCustomersMock = vi.mocked(listPrivacyCustomers);

describe('CustomersPage', () => {
  it('shows an explicit empty state when the API returns no users', async () => {
    listPrivacyCustomersMock.mockResolvedValue([]);

    render(
      <MemoryRouter>
        <CustomersPage />
      </MemoryRouter>
    );

    expect(await screen.findByText('مشتری‌ای پیدا نشد')).toBeInTheDocument();
    expect(screen.getByText(/اطلاعات تماس به‌صورت ماسک‌شده/)).toBeInTheDocument();
  });

  it('renders the masked customer fields returned by the privacy endpoint', async () => {
    listPrivacyCustomersMock.mockResolvedValue([
      { id: '1', email: 's****@example.com', displayName: 'کارشناس فروش', isActive: true, addressCount: 1 },
      { id: '2', email: 'o***@example.com', displayName: 'کاربر غیرفعال', isActive: false, addressCount: 0 }
    ]);

    render(
      <MemoryRouter>
        <CustomersPage />
      </MemoryRouter>
    );

    expect(await screen.findByText('کارشناس فروش')).toBeInTheDocument();
    expect(screen.getByText('s****@example.com')).toBeInTheDocument();
    const table = screen.getByRole('table');
    expect(within(table).getByText('فعال')).toBeInTheDocument();
    expect(within(table).getByText('غیرفعال')).toBeInTheDocument();
  });
});
