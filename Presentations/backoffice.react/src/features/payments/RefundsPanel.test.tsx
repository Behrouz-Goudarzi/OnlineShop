import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ApiError } from '../../api/errors';
import { createRefund } from '../../api/resources/payments/actions/createRefund';
import { listRefunds } from '../../api/resources/payments/actions/listRefunds';
import { listRejectedRefundRegistrations } from '../../api/resources/payments/actions/listRejectedRefundRegistrations';
import { verifyPendingPayments } from '../../api/resources/payments/actions/verifyPending';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { RefundsPanel } from './RefundsPanel';

vi.mock('../../api/resources/payments/actions/createRefund', () => ({ createRefund: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listRefunds', () => ({ listRefunds: vi.fn() }));
vi.mock('../../api/resources/payments/actions/listRejectedRefundRegistrations', () => ({ listRejectedRefundRegistrations: vi.fn() }));
vi.mock('../../api/resources/payments/actions/verifyPending', () => ({ verifyPendingPayments: vi.fn() }));

describe('RefundsPanel currency and idempotent retry', () => {
  afterEach(() => vi.clearAllMocks());

  it('labels and sends the selected unit, then retries an unknown result with the same key and body', async () => {
    const user = userEvent.setup();
    vi.mocked(listRefunds).mockResolvedValue([]);
    vi.mocked(listRejectedRefundRegistrations).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 1 });
    vi.mocked(createRefund)
      .mockRejectedValueOnce(new ApiError('network unknown', 0))
      .mockResolvedValueOnce({
        id: 'refund-1', orderId: 'order-1', amount: 20_000, currency: 'IRR', destination: 'Wallet',
        status: 'Requested', reason: '', createdAt: '2026-12-03T00:00:00Z'
      });

    render(<ToastProvider><RefundsPanel /></ToastProvider>);
    await user.type(await screen.findByLabelText('شناسه سفارش'), 'order-1');
    await user.type(screen.getByLabelText('مبلغ'), '20000');
    await user.selectOptions(screen.getByLabelText('واحد پرداخت سفارش'), 'IRR');
    expect(screen.getByLabelText('مبلغ (ریال)')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'ثبت بازگشت' }));

    const retry = await screen.findByRole('button', { name: 'پیگیری همان درخواست' });
    expect(screen.getByLabelText('مبلغ (ریال)')).toBeDisabled();
    await user.click(retry);

    await waitFor(() => expect(createRefund).toHaveBeenCalledTimes(2));
    const first = vi.mocked(createRefund).mock.calls[0];
    const second = vi.mocked(createRefund).mock.calls[1];
    expect(first[0]).toEqual({ orderId: 'order-1', amount: 20_000, currency: 'IRR', destination: 'Wallet', reason: null });
    expect(second[0]).toEqual(first[0]);
    expect(second[1]).toBe(first[1]);
    expect(await screen.findByText('درخواست ۲۰٬۰۰۰ ریال ثبت شد و در انتظار تطبیق است.')).toBeInTheDocument();
  });

  it('renders each historical refund with the currency returned by the API', async () => {
    vi.mocked(listRefunds).mockResolvedValue([{
      id: 'refund-history', orderId: 'order-history', amount: 20_000, currency: 'IRR', destination: 'Wallet',
      status: 'Succeeded', reason: '', createdAt: '2026-12-03T00:00:00Z'
    }]);
    vi.mocked(listRejectedRefundRegistrations).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 1 });

    render(<ToastProvider><RefundsPanel /></ToastProvider>);

    expect(await screen.findByText('۲۰٬۰۰۰ ریال')).toBeInTheDocument();
  });

  it('shows one safe row per rejected payment and pages without exposing callback secrets', async () => {
    vi.mocked(listRefunds).mockResolvedValue([]);
    vi.mocked(listRejectedRefundRegistrations).mockResolvedValue({
      items: [{
        orderId: 'order-1', paymentTransactionId: 'payment-2', amount: 123_450, currency: 'IRR',
        occurredAt: '2026-12-03T00:00:00Z', recordedReason: 'verified:overpaid:refund-not-registered'
      }],
      page: 1, pageSize: 20, totalCount: 21, totalPages: 2
    });

    render(<ToastProvider><RefundsPanel /></ToastProvider>);

    expect(await screen.findByRole('heading', { name: 'ثبت بازپرداخت رد شده' })).toBeInTheDocument();
    expect(await screen.findByText('payment-2')).toBeInTheDocument();
    expect(screen.getByText('order-1')).toBeInTheDocument();
    expect(screen.getByText('۱۲۳٬۴۵۰ ریال')).toBeInTheDocument();
    expect(screen.queryByText(/token|signature|rawBody|secret/i)).not.toBeInTheDocument();

    await userEvent.setup().click(screen.getByRole('button', { name: 'صفحه بعد' }));
    await waitFor(() => expect(listRejectedRefundRegistrations).toHaveBeenLastCalledWith(2, 20, expect.any(AbortSignal)));
  });

  it('keeps a successful empty refund list visible when the rejected-registration read fails', async () => {
    vi.mocked(listRefunds).mockResolvedValue([]);
    vi.mocked(listRejectedRefundRegistrations).mockRejectedValue(new Error('خطای فهرست ثبت‌های ردشده'));

    render(<ToastProvider><RefundsPanel /></ToastProvider>);

    expect(await screen.findByRole('heading', { name: 'بازگشت وجهی ثبت نشده است' })).toBeInTheDocument();
    expect(await screen.findByRole('alert')).toHaveTextContent('خطای فهرست ثبت‌های ردشده');
    expect(screen.queryByText('موردی برای نمایش ثبت نشده است.')).not.toBeInTheDocument();
  });

  it('keeps a successful empty rejected-registration list visible when the refund read fails', async () => {
    vi.mocked(listRefunds).mockRejectedValue(new Error('خطای فهرست بازپرداخت‌ها'));
    vi.mocked(listRejectedRefundRegistrations).mockResolvedValue({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 1 });

    render(<ToastProvider><RefundsPanel /></ToastProvider>);

    expect(await screen.findByRole('alert')).toHaveTextContent('خطای فهرست بازپرداخت‌ها');
    expect(await screen.findByText('موردی برای نمایش ثبت نشده است.')).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'بازگشت وجهی ثبت نشده است' })).not.toBeInTheDocument();
  });

  it('retries only the failed read-only list request', async () => {
    const user = userEvent.setup();
    vi.mocked(listRefunds).mockResolvedValue([]);
    vi.mocked(listRejectedRefundRegistrations)
      .mockRejectedValueOnce(new Error('خواندن ناموفق'))
      .mockResolvedValueOnce({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 1 });

    render(<ToastProvider><RefundsPanel /></ToastProvider>);
    await user.click(await screen.findByRole('button', { name: 'تلاش دوباره برای خواندن این فهرست' }));

    await waitFor(() => expect(listRejectedRefundRegistrations).toHaveBeenCalledTimes(2));
    expect(listRefunds).toHaveBeenCalledTimes(1);
    expect(createRefund).not.toHaveBeenCalled();
    expect(verifyPendingPayments).not.toHaveBeenCalled();
  });
});
