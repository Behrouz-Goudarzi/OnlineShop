import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createPaymentChannel } from '../../api/resources/payments/actions/createPaymentChannel';
import { ApiError } from '../../api/errors';
import { listPaymentChannels } from '../../api/resources/payments/actions/listPaymentChannels';
import { listAccounts } from '../../api/resources/accounting/actions/listAccounts';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { PaymentsPage } from './PaymentsPage';

vi.mock('../../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: vi.fn() }));
vi.mock('../../api/resources/accounting/actions/listAccounts', () => ({ listAccounts: vi.fn() }));
vi.mock('../../api/resources/payments/actions/createPaymentChannel', () => ({ createPaymentChannel: vi.fn() }));
vi.mock('./RefundsPanel', () => ({ RefundsPanel: () => null }));

describe('PaymentsPage', () => {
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

  it('keeps account selection empty and prevents submission when the initial account list is empty', async () => {
    const user = userEvent.setup();
    vi.mocked(listPaymentChannels).mockResolvedValue([]);
    vi.mocked(listAccounts).mockResolvedValue([]);

    render(<ToastProvider><PaymentsPage /></ToastProvider>);

    const accountSelect = await screen.findByLabelText('سرفصل حسابداری');
    expect(accountSelect).toHaveValue('');
    expect(screen.getByRole('option', { name: 'حسابی ثبت نشده است' })).toBeInTheDocument();
    await user.type(screen.getByLabelText('نام کانال'), 'کانال محلی');
    await user.click(screen.getByRole('button', { name: 'ساخت کانال' }));

    expect(createPaymentChannel).not.toHaveBeenCalled();
    expect(await screen.findByRole('alert')).toHaveTextContent('سرفصل حسابداری را انتخاب کنید.');
  });

  it('clears a previous account selection when a refresh returns an empty account list', async () => {
    const user = userEvent.setup();
    vi.mocked(listPaymentChannels).mockResolvedValue([]);
    vi.mocked(listAccounts)
      .mockResolvedValue([])
      .mockResolvedValueOnce([{ id: 'account-a', code: '100', name: 'حساب A', type: 'Asset' }])
      .mockResolvedValueOnce([]);

    render(<ToastProvider><PaymentsPage /></ToastProvider>);

    const accountSelect = await screen.findByLabelText('سرفصل حسابداری');
    await waitFor(() => expect(accountSelect).toHaveValue('account-a'));
    await user.click(screen.getByRole('button', { name: 'به‌روزرسانی' }));
    await waitFor(() => expect(listAccounts).toHaveBeenCalledTimes(2));
    await waitFor(() => expect(accountSelect).toHaveValue(''));
    expect(screen.getByRole('option', { name: 'حسابی ثبت نشده است' })).toBeInTheDocument();

    await user.type(screen.getByLabelText('نام کانال'), 'کانال محلی');
    await user.click(screen.getByRole('button', { name: 'ساخت کانال' }));

    expect(createPaymentChannel).not.toHaveBeenCalled();
    expect(await screen.findByRole('alert')).toHaveTextContent('سرفصل حسابداری را انتخاب کنید.');
  });

  it('shows a safe operation error without exposing raw client details', async () => {
    const user = userEvent.setup();
    const syntheticMarker = 'OS092_SYNTHETIC_ERROR_MARKER';
    vi.mocked(listPaymentChannels).mockResolvedValue([]);
    vi.mocked(listAccounts).mockResolvedValue([
      { id: 'account-1', code: '100', name: 'حساب تست', type: 'Asset' }
    ]);
    vi.mocked(createPaymentChannel).mockRejectedValueOnce(
      new ApiError(syntheticMarker, 500, { detail: syntheticMarker })
    );

    render(<ToastProvider><PaymentsPage /></ToastProvider>);
    const accountSelect = await screen.findByLabelText('سرفصل حسابداری');
    const nameInput = screen.getByLabelText('نام کانال');
    await user.type(nameInput, 'کانال آزمایشی');
    await user.type(screen.getByLabelText('درگاه / ارائه‌دهنده'), 'ارائه‌دهنده آزمایشی');
    await user.type(screen.getByLabelText('نام پایانه'), 'پایانه آزمایشی');
    await user.click(screen.getByRole('button', { name: 'ساخت کانال' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('ساخت کانال پرداخت انجام نشد.');
    expect(alert).not.toHaveTextContent(syntheticMarker);
    expect(screen.queryByText(syntheticMarker, { exact: false })).not.toBeInTheDocument();
    expect(nameInput).toHaveValue('کانال آزمایشی');
    expect(nameInput).toBeEnabled();
    expect(accountSelect).toHaveValue('account-1');
    expect(screen.getByLabelText('درگاه / ارائه‌دهنده')).toHaveValue('ارائه‌دهنده آزمایشی');
    expect(screen.getByLabelText('نام پایانه')).toHaveValue('پایانه آزمایشی');
    expect(createPaymentChannel).toHaveBeenCalledTimes(1);
  });
});
