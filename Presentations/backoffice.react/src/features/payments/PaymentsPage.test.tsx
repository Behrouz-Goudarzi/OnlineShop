import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { listAccounts } from '../../api/resources/accounting/actions/listAccounts';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { PaymentsPage } from './PaymentsPage';

vi.mock('../../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: vi.fn() }));
vi.mock('../../api/resources/accounting/actions/listAccounts', () => ({ listAccounts: vi.fn() }));
vi.mock('./RefundsPanel', () => ({ RefundsPanel: () => null }));

describe('PaymentsPage channel status', () => {
  afterEach(() => vi.clearAllMocks());

  it('shows the inactive status as text only on the inactive channel row', async () => {
    vi.mocked(listPaymentChannels).mockResolvedValue([
      {
        id: 'channel-active', name: 'کانال فعال', kind: 'OnlineGateway', provider: null,
        terminalName: null, accountingAccountId: 'account-1', isActive: true
      },
      {
        id: 'channel-inactive', name: 'کانال غیرفعال', kind: 'OnlineGateway', provider: null,
        terminalName: null, accountingAccountId: 'account-1', isActive: false
      }
    ]);
    vi.mocked(listAccounts).mockResolvedValue([
      { id: 'account-1', code: '100', name: 'حساب تست', type: 'Asset' }
    ]);

    render(<ToastProvider><PaymentsPage /></ToastProvider>);

    const inactiveRow = await screen.findByText('کانال غیرفعال').then((element) => element.closest('tr'));
    const activeRow = screen.getByText('کانال فعال').closest('tr');
    expect(inactiveRow).not.toBeNull();
    expect(activeRow).not.toBeNull();
    expect(within(inactiveRow!).getByText('غیرفعال')).toBeInTheDocument();
    expect(within(activeRow!).getByText('فعال')).toBeInTheDocument();
    expect(within(activeRow!).queryByText('غیرفعال')).not.toBeInTheDocument();
  });
});
