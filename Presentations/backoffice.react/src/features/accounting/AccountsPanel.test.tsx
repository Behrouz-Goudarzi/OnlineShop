import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { createAccount } from '../../api/resources/accounting/actions/createAccount';
import { AccountsPanel } from './AccountsPanel';

vi.mock('../../api/resources/accounting/actions/createAccount', () => ({ createAccount: vi.fn() }));

const createAccountMock = vi.mocked(createAccount);

describe('AccountsPanel', () => {
  it('shows the server message when creating an account fails', async () => {
    const user = userEvent.setup();
    createAccountMock.mockRejectedValue(new Error('کد حساب تکراری است.'));

    render(
      <ToastProvider>
        <AccountsPanel accounts={[]} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.type(screen.getByLabelText('کد حساب'), '1101');
    await user.type(screen.getByLabelText('نام حساب'), 'صندوق');
    await user.click(screen.getByRole('button', { name: 'ساخت حساب' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('کد حساب تکراری است.');
    expect(createAccountMock).toHaveBeenCalledWith({ code: '1101', name: 'صندوق', type: 1, parentId: null });
  });

  it('gives same-named accounts distinct accessible cell names using their ids', () => {
    render(
      <ToastProvider>
        <AccountsPanel
          accounts={[
            { id: 'account-101', code: '1101', name: 'صندوق', type: 'Asset' },
            { id: 'account-202', code: '1102', name: 'صندوق', type: 'Asset' }
          ]}
          onChanged={() => undefined}
        />
      </ToastProvider>
    );

    expect(screen.getByRole('cell', { name: 'صندوق، شناسه حساب account-101' })).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'صندوق، شناسه حساب account-202' })).toBeInTheDocument();
  });
});
