import { describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { listUsers } from '../../api/resources/users/actions/listUsers';
import { CustomersPage } from './CustomersPage';

vi.mock('../../api/resources/users/actions/listUsers', () => ({ listUsers: vi.fn() }));

const listUsersMock = vi.mocked(listUsers);

describe('CustomersPage', () => {
  it('shows an explicit empty state when the API returns no users', async () => {
    listUsersMock.mockResolvedValue([]);

    render(
      <MemoryRouter>
        <CustomersPage />
      </MemoryRouter>
    );

    expect(await screen.findByText('کاربری ثبت نشده است')).toBeInTheDocument();
    expect(screen.getByText(/تعداد سفارش، مبلغ خرید/)).toBeInTheDocument();
  });

  it('renders only the fields the users endpoint returns', async () => {
    listUsersMock.mockResolvedValue([
      { id: '1', email: 'staff@example.com', displayName: 'کارشناس فروش', isActive: true },
      { id: '2', email: 'off@example.com', displayName: 'کاربر غیرفعال', isActive: false }
    ]);

    render(
      <MemoryRouter>
        <CustomersPage />
      </MemoryRouter>
    );

    expect(await screen.findByText('کارشناس فروش')).toBeInTheDocument();
    expect(screen.getByText('staff@example.com')).toBeInTheDocument();
    const table = screen.getByRole('table');
    expect(within(table).getByText('فعال')).toBeInTheDocument();
    expect(within(table).getByText('غیرفعال')).toBeInTheDocument();
  });
});
