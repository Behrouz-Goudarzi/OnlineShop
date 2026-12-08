import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { listReturns } from '../../api/resources/returns/actions/listReturns';
import { getReturn } from '../../api/resources/returns/actions/getReturn';
import { decideReturn } from '../../api/resources/returns/actions/decideReturn';
import { refundReturn } from '../../api/resources/returns/actions/refundReturn';
import { requestReturnRefund } from '../../api/resources/returns/actions/requestReturnRefund';
import type { ReturnItem } from '../../api/resources/returns/types';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { ReturnsPage } from './ReturnsPage';

vi.mock('../../api/resources/returns/actions/listReturns', () => ({ listReturns: vi.fn() }));
vi.mock('../../api/resources/returns/actions/getReturn', () => ({ getReturn: vi.fn() }));
vi.mock('../../api/resources/returns/actions/decideReturn', () => ({ decideReturn: vi.fn() }));
vi.mock('../../api/resources/returns/actions/refundReturn', () => ({ refundReturn: vi.fn() }));
vi.mock('../../api/resources/returns/actions/requestReturnRefund', () => ({ requestReturnRefund: vi.fn() }));

const listReturnsMock = vi.mocked(listReturns);
const getReturnMock = vi.mocked(getReturn);
const decideReturnMock = vi.mocked(decideReturn);
const refundReturnMock = vi.mocked(refundReturn);
const requestReturnRefundMock = vi.mocked(requestReturnRefund);

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

const inspectedReturn: ReturnItem = {
  id: '11111111-1111-1111-1111-111111111111',
  orderId: '22222222-2222-2222-2222-222222222222',
  status: 'Inspected',
  statusTitle: 'بازرسی‌شده',
  reason: 'Other',
  reasonTitle: 'سایر',
  destination: 'Wallet',
  currency: 'IRR',
  requestedAt: '2026-12-01T10:00:00Z',
  refundAmount: 100_000,
  shippingRefund: 0,
  totalRefund: 100_000,
  photoUrls: [],
  lines: [{
    productId: '33333333-3333-3333-3333-333333333333',
    productName: 'کالای آزمایشی',
    quantity: 1,
    boughtQuantity: 1,
    paidLineTotal: 100_000,
    refundableAmount: 100_000
  }],
  ageDays: 1
};

function renderReturns() {
  return render(
    <MemoryRouter>
      <ToastProvider>
        <ReturnsPage />
      </ToastProvider>
    </MemoryRouter>
  );
}

describe('ReturnsPage', () => {
  beforeEach(() => {
    listReturnsMock.mockResolvedValue({ items: [inspectedReturn], page: 1, pageSize: 20, totalCount: 1 });
    getReturnMock.mockResolvedValue(inspectedReturn);
  });

  afterEach(() => vi.clearAllMocks());

  it('keeps explicit refund request and finalization separate for inspected returns', async () => {
    const user = userEvent.setup();
    refundReturnMock.mockResolvedValue({ ...inspectedReturn, status: 'Refunded', statusTitle: 'بازپرداخت‌شده' });
    renderReturns();

    await user.click(await screen.findByRole('button', { name: 'بررسی' }));

    expect(await screen.findByRole('button', { name: 'درخواست بازپرداخت' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'نهایی‌سازی با شاهد مالی' })).toBeInTheDocument();
    expect(requestReturnRefundMock).not.toHaveBeenCalled();
    expect(refundReturnMock).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'نهایی‌سازی با شاهد مالی' }));
    expect(refundReturnMock).toHaveBeenCalledTimes(1);
    expect(requestReturnRefundMock).not.toHaveBeenCalled();
  });

  it('starts the financial request only after the explicit request button is clicked', async () => {
    const user = userEvent.setup();
    requestReturnRefundMock.mockResolvedValue({
      refundId: '44444444-4444-4444-4444-444444444444',
      returnRequestId: inspectedReturn.id,
      status: 'Requested'
    });
    renderReturns();

    await user.click(await screen.findByRole('button', { name: 'بررسی' }));
    await user.click(await screen.findByRole('button', { name: 'درخواست بازپرداخت' }));

    expect(requestReturnRefundMock).toHaveBeenCalledTimes(1);
    expect(requestReturnRefundMock).toHaveBeenCalledWith(inspectedReturn.id, expect.stringContaining(inspectedReturn.id));
    expect(refundReturnMock).not.toHaveBeenCalled();
    expect(await screen.findByRole('status')).toHaveTextContent('درخواست مالی ثبت شد؛ وضعیت ثبت‌شده: Requested.');
  });

  it('labels a historical refunded record as unverified instead of asserting a financial outcome', async () => {
    const user = userEvent.setup();
    const historicalReturn: ReturnItem = {
      ...inspectedReturn,
      status: 'Refunded',
      statusTitle: 'بازپرداخت‌شده',
      refundedAt: '2026-11-20T10:00:00Z',
      refundReference: 'wallet:historic-reference'
    };
    listReturnsMock.mockResolvedValue({ items: [historicalReturn], page: 1, pageSize: 20, totalCount: 1 });
    getReturnMock.mockResolvedValue(historicalReturn);
    renderReturns();

    await user.click(await screen.findByRole('button', { name: 'بررسی' }));

    expect(await screen.findAllByText('ثبت‌شده در سابقه؛ نتیجهٔ مالی تطبیق‌نشده')).toHaveLength(2);
    expect(screen.getByRole('status')).toHaveTextContent(
      'این وضعیت از سابقهٔ مرجوعی است؛ نتیجهٔ مالی به این درخواست قابل انتساب نیست.'
    );
    expect(refundReturnMock).not.toHaveBeenCalled();
  });

  it('keeps the latest selected return details when an earlier lookup resolves late', async () => {
    const user = userEvent.setup();
    const returnA: ReturnItem = {
      ...inspectedReturn,
      id: 'return-a',
      orderId: 'order-a',
      reasonNote: undefined,
      lines: [{ ...inspectedReturn.lines[0], productName: 'A-DETAIL-MARKER' }]
    };
    const returnB: ReturnItem = {
      ...inspectedReturn,
      id: 'return-b',
      orderId: 'order-b',
      reasonNote: undefined,
      lines: [{ ...inspectedReturn.lines[0], productName: 'B-DETAIL-MARKER' }]
    };
    const detailsA: ReturnItem = { ...returnA, reasonNote: 'A-DETAIL-MARKER' };
    const detailsB: ReturnItem = { ...returnB, reasonNote: 'B-DETAIL-MARKER' };
    const requestA = deferred<ReturnItem>();
    const requestB = deferred<ReturnItem>();
    listReturnsMock.mockResolvedValue({ items: [returnA, returnB], page: 1, pageSize: 20, totalCount: 2 });
    getReturnMock.mockImplementation((id) => id === returnA.id ? requestA.promise : requestB.promise);
    renderReturns();

    const reviewButtons = await screen.findAllByRole('button', { name: 'بررسی' });
    await user.click(reviewButtons[0]);
    expect(getReturnMock).toHaveBeenNthCalledWith(1, returnA.id);
    await user.click(reviewButtons[1]);
    expect(getReturnMock).toHaveBeenNthCalledWith(2, returnB.id);

    await act(async () => { requestB.resolve(detailsB); await requestB.promise; });
    const dialog = screen.getByRole('dialog');
    expect(within(dialog).getByText('B-DETAIL-MARKER')).toBeInTheDocument();
    expect(within(dialog).queryByText('A-DETAIL-MARKER')).not.toBeInTheDocument();

    await act(async () => { requestA.resolve(detailsA); await requestA.promise; });
    const detailTextAfterLateA = dialog.textContent ?? '';
    expect(detailTextAfterLateA).toContain('B-DETAIL-MARKER');
    expect(detailTextAfterLateA).not.toContain('A-DETAIL-MARKER');
  });

  it('keeps the confirmed row status and shows the error when a decision fails', async () => {
    const user = userEvent.setup();
    const requestedReturn: ReturnItem = {
      ...inspectedReturn,
      id: 'return-requested',
      status: 'Requested',
      statusTitle: 'ثبت‌شده',
      reasonNote: undefined
    };
    const pendingDecision = deferred<ReturnItem>();
    listReturnsMock.mockResolvedValue({ items: [requestedReturn], page: 1, pageSize: 20, totalCount: 1 });
    getReturnMock.mockResolvedValue(requestedReturn);
    decideReturnMock.mockReturnValue(pendingDecision.promise);
    renderReturns();

    await user.click(await screen.findByRole('button', { name: 'بررسی' }));
    const row = screen.getByRole('row', { name: /ثبت‌شده/ });
    expect(within(row).getByText('ثبت‌شده')).toBeInTheDocument();

    await user.click(await screen.findByRole('button', { name: 'تأیید' }));
    expect(decideReturnMock).toHaveBeenCalledWith(requestedReturn.id, 'approve', {
      note: null,
      approvedLinesAmount: null
    });
    expect(within(row).getByText('ثبت‌شده')).toBeInTheDocument();
    expect(within(row).queryByText('تأییدشده')).not.toBeInTheDocument();

    await act(async () => {
      pendingDecision.reject(new Error('تأیید آزمایشی ناموفق بود.'));
      await pendingDecision.promise.catch(() => undefined);
    });

    expect(within(row).getByText('ثبت‌شده')).toBeInTheDocument();
    expect(within(row).queryByText('تأییدشده')).not.toBeInTheDocument();
    expect(await screen.findByText('تأیید آزمایشی ناموفق بود.')).toBeVisible();
    expect(screen.queryByText(/وضعیت مرجوعی به/)).not.toBeInTheDocument();
  });
});
