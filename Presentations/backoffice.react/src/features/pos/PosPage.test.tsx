import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { indexedDB } from 'fake-indexeddb';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../../api/errors';
import { enqueuePosSale, listQueuedPosSales, type QueuedPosSale } from './posSaleQueue';

const api = vi.hoisted(() => ({ get: vi.fn(), post: vi.fn(), reportKind: 'X', heldLines: [] as unknown[] }));
const auth = vi.hoisted(() => ({ userId: 'cashier-1', sessionIdentity: 'session-cashier-1' }));
vi.mock('../../api/client', () => api);
vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({
    user: { id: auth.userId, email: `${auth.userId}@example.com`, name: 'Cashier', displayName: 'Cashier', roles: ['Cashier'] },
    getReceiptLookupSession: () => ({ status: 'authenticated', operatorId: auth.userId, sessionIdentity: auth.sessionIdentity, impersonating: false })
  })
}));

import { PosPage } from './PosPage';

describe('PosPage', () => {
  afterEach(async () => {
    await new Promise<void>((resolve) => {
      const request = indexedDB.deleteDatabase('pos-queue');
      request.onsuccess = () => resolve();
      request.onerror = () => resolve();
      request.onblocked = () => resolve();
    });
    vi.unstubAllGlobals();
  });

  beforeEach(() => {
    api.get.mockReset();
    api.post.mockReset();
    api.reportKind = 'X';
    api.heldLines = [];
    auth.userId = 'cashier-1';
    auth.sessionIdentity = 'session-cashier-1';
    api.get.mockImplementation((path: string) => {
      if (path === 'api/pos/terminals') return Promise.resolve([{ id: 'terminal-1', code: 'C1', name: 'صندوق یک', isActive: true }]);
      if (path === 'api/pos/shifts/shift-1/held-baskets') return Promise.resolve([]);
      if (path === 'api/pos/shifts/shift-1/report') return Promise.resolve({ kind: api.reportKind, id: 'shift-1', openingCash: 500000,
        expectedCash: 650000, closingCash: api.reportKind === 'Z' ? 650000 : null, cashDifference: api.reportKind === 'Z' ? 0 : null,
        openedAt: '2026-11-30T00:00:00Z', closedAt: api.reportKind === 'Z' ? '2026-11-30T01:00:00Z' : null,
        saleCount: 1, salesTotal: 150000, voidedSaleCount: 0, cashRefundTotal: 0,
        latestReceiptNumber: 1, payments: [{ method: 'Cash', total: 150000, count: 1 }] });
      if (path.startsWith('api/catalog/barcodes/')) return Promise.resolve({
        productId: 'product-1', name: 'نخود', sku: 'SKU-1', barcode: '55123457', salesUnit: 'کیلوگرم',
        pricePerUnit: 150000, minimumQuantity: 1, orderIncrement: 1
      });
      return Promise.resolve(null);
    });
  });

  it('opens a shift for the selected active terminal', async () => {
    const user = userEvent.setup();
    api.post.mockImplementation((path: string, body?: { lines?: Array<Record<string, unknown>> }) => {
      if (path === 'api/pos/shifts') return Promise.resolve({ id: 'shift-1', terminalId: 'terminal-1', openingCash: 500000, expectedCash: 500000 });
      if (path === 'api/pos/baskets/hold') {
        api.heldLines = body?.lines ?? [];
        return Promise.resolve({ id: 'held-1', heldAt: '2026-11-30T00:01:00Z', lineCount: 1, preview: 'نخود' });
      }
      if (path === 'api/pos/baskets/held-1/resume') return Promise.resolve({ id: 'held-1', lines: api.heldLines });
      if (path === 'api/pos/sales/quote') return Promise.resolve({ total: 150000, currency: 'IRR', lines: [{
        productId: 'product-1', name: 'نخود', unitPrice: 150000, quantity: 1, gross: 150000, discount: 0, tax: 0, net: 150000
      }] });
      if (path === 'api/pos/sales') return Promise.resolve({ id: 'sale-1', receiptNumber: 1, total: 150000,
        createdAt: '2026-11-30T00:00:00Z', lines: [], payments: [{ method: 'Cash', amount: 150000 }] });
      if (path === 'api/pos/shifts/shift-1/close') return Promise.resolve({ id: 'shift-1', cashDifference: 0 });
      return Promise.reject(new Error('unexpected endpoint'));
    });
    render(<MemoryRouter><PosPage /></MemoryRouter>);

    const terminalSelect = await screen.findByLabelText('صندوق فروش');
    await within(terminalSelect).findByRole('option', { name: 'C1 — صندوق یک' });
    await user.selectOptions(terminalSelect, 'terminal-1');
    await user.type(screen.getByLabelText('موجودی نقدی اولیه (ریال)'), '500000');
    await user.click(screen.getByRole('button', { name: 'بازکردن شیفت' }));

    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/shifts', {
      terminalId: 'terminal-1', openingCash: 500000
    }, { auth: true }));
    expect(await screen.findByText(/باز/)).toBeInTheDocument();
    expect(screen.getByLabelText(/بارکد کالا/)).toHaveAttribute('inputmode', 'none');
    expect(screen.getByLabelText(/بارکد کالا/)).toHaveAttribute('enterkeyhint', 'search');
    await user.type(screen.getByLabelText(/بارکد کالا/), '55123457{Enter}');
    expect(await screen.findByText(/نخود/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'افزودن به سبد' }));
    await user.click(screen.getByRole('button', { name: 'نگه‌داشتن سبد' }));
    expect(api.post).toHaveBeenCalledWith('api/pos/baskets/hold', expect.objectContaining({
      shiftId: 'shift-1', lines: [expect.objectContaining({ productId: 'product-1', quantity: 1 })]
    }), { auth: true });
    await user.click(await screen.findByRole('button', { name: 'بازیابی سبد' }));
    expect(api.post).toHaveBeenCalledWith('api/pos/baskets/held-1/resume', {}, { auth: true });
    expect(await screen.findByText('نخود')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByRole('button', { name: /ثبت فروش/ })).toBeEnabled());
    await user.click(screen.getByRole('button', { name: /ثبت فروش/ }));
    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/sales', {
      shiftId: 'shift-1', lines: [{ productId: 'product-1', quantity: 1 }], payments: [{ method: 'Cash', amount: 150000 }]
    }, expect.objectContaining({ auth: true, idempotencyKey: expect.any(String) })));
    expect(await screen.findByText(/فروش با رسید/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /گزارش میان‌شیفت X/ }));
    expect(await screen.findByText('گزارش X صندوق')).toBeInTheDocument();
    expect(api.get).toHaveBeenCalledWith('api/pos/shifts/shift-1/report', { auth: true });
    await user.type(screen.getByLabelText('وجه نقد شمارش‌شده'), '650000');
    api.reportKind = 'Z';
    await user.click(screen.getByRole('button', { name: 'بستن شیفت' }));
    expect(await screen.findByText('گزارش Z صندوق')).toBeInTheDocument();
  });

  it('queues a completed sale locally while offline and exposes the pending sync count', async () => {
    vi.stubGlobal('indexedDB', indexedDB);
    vi.stubGlobal('navigator', Object.create(window.navigator, { onLine: { configurable: true, value: false } }));
    const user = userEvent.setup();
    api.post.mockImplementation((path: string) => {
      if (path === 'api/pos/shifts') return Promise.resolve({ id: 'shift-1', terminalId: 'terminal-1', openingCash: 0, expectedCash: 0 });
      if (path === 'api/pos/sales/quote') return Promise.resolve({ total: 150000, currency: 'IRR', lines: [{
        productId: 'product-1', name: 'نخود', unitPrice: 150000, quantity: 1, gross: 150000, discount: 0, tax: 0, net: 150000
      }] });
      return Promise.reject(new Error(`unexpected endpoint: ${path}`));
    });

    render(<MemoryRouter><PosPage /></MemoryRouter>);
    const terminalSelect = await screen.findByLabelText('صندوق فروش');
    await within(terminalSelect).findByRole('option', { name: 'C1 — صندوق یک' });
    await user.selectOptions(terminalSelect, 'terminal-1');
    await user.type(screen.getByLabelText('موجودی نقدی اولیه (ریال)'), '0');
    await user.click(screen.getByRole('button', { name: 'بازکردن شیفت' }));
    await user.type(await screen.findByLabelText(/بارکد کالا/), '55123457{Enter}');
    await user.click(await screen.findByRole('button', { name: 'افزودن به سبد' }));
    await user.click(await screen.findByRole('button', { name: /ثبت فروش/ }));

    expect(await screen.findByText(/فروش آفلاین ثبت محلی شد/)).toBeInTheDocument();
    expect(await screen.findByText(/۱ فروش در صف همگام‌سازی است/)).toBeInTheDocument();
    expect(api.post).not.toHaveBeenCalledWith('api/pos/sales', expect.anything(), expect.anything());
    await expect(listQueuedPosSales()).resolves.toHaveLength(1);
  });

  it('retries a timed-out queued sale with the same idempotency key and one queue record', async () => {
    vi.stubGlobal('indexedDB', indexedDB);
    vi.stubGlobal('navigator', Object.create(window.navigator, { onLine: { configurable: true, value: false } }));
    const user = userEvent.setup();
    let rejectFirstSync!: (reason: unknown) => void;
    const firstSync = new Promise<never>((_resolve, reject) => { rejectFirstSync = reject; });
    const sale = { id: 'recorded-sale-1', receiptNumber: 1, total: 150000, createdAt: '2026-12-01T10:00:00Z',
      lines: [], payments: [{ method: 'Cash', amount: 150000 }] };
    api.post.mockImplementation((path: string) => {
      if (path === 'api/pos/shifts') return Promise.resolve({ id: 'shift-1', terminalId: 'terminal-1', openingCash: 0, expectedCash: 0 });
      if (path === 'api/pos/sales/quote') return Promise.resolve({ total: 150000, currency: 'IRR', lines: [{
        productId: 'product-1', name: 'نخود', unitPrice: 150000, quantity: 1, gross: 150000, discount: 0, tax: 0, net: 150000
      }] });
      if (path === 'api/pos/sales') return firstSync;
      return Promise.reject(new Error(`unexpected endpoint: ${path}`));
    });

    render(<MemoryRouter><PosPage /></MemoryRouter>);
    const terminalSelect = await screen.findByLabelText('صندوق فروش');
    await within(terminalSelect).findByRole('option', { name: 'C1 — صندوق یک' });
    await user.selectOptions(terminalSelect, 'terminal-1');
    await user.type(screen.getByLabelText('موجودی نقدی اولیه (ریال)'), '0');
    await user.click(screen.getByRole('button', { name: 'بازکردن شیفت' }));
    await user.type(await screen.findByLabelText(/بارکد کالا/), '55123457{Enter}');
    await user.click(await screen.findByRole('button', { name: 'افزودن به سبد' }));
    await user.click(await screen.findByRole('button', { name: /ثبت فروش/ }));

    expect(await screen.findByText(/فروش آفلاین ثبت محلی شد/)).toBeInTheDocument();
    const [queuedSale] = await listQueuedPosSales();
    expect(queuedSale).toBeDefined();

    vi.stubGlobal('navigator', Object.create(window.navigator, { onLine: { configurable: true, value: true } }));
    window.dispatchEvent(new Event('online'));
    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/sales', queuedSale.request,
      { auth: true, idempotencyKey: queuedSale.id }));
    rejectFirstSync(new ApiError('network timeout', 0));

    expect(await screen.findByRole('status')).toHaveTextContent('همگام‌سازی فروش‌های آفلاین کامل نشد؛ فروش‌ها در صف باقی ماندند.');
    await expect(listQueuedPosSales()).resolves.toEqual([queuedSale]);

    api.post.mockImplementation((path: string) => path === 'api/pos/sales' ? Promise.resolve(sale) : Promise.reject(new Error(`unexpected endpoint: ${path}`)));
    await user.click(screen.getByRole('button', { name: 'همگام‌سازی' }));

    await waitFor(() => expect(api.post.mock.calls.filter(([path]) => path === 'api/pos/sales')).toHaveLength(2));
    const saleCalls = api.post.mock.calls.filter(([path]) => path === 'api/pos/sales');
    expect(saleCalls[1][2]).toEqual({ auth: true, idempotencyKey: queuedSale.id });
    expect(await screen.findByRole('status')).toHaveTextContent('فروش‌های آفلاین همگام‌سازی شدند.');
    await expect(listQueuedPosSales()).resolves.toEqual([]);
  });

  it('does not sync a queued sale owned by the previous operator', async () => {
    vi.stubGlobal('indexedDB', indexedDB);
    vi.stubGlobal('navigator', Object.create(window.navigator, { onLine: { configurable: true, value: false } }));
    auth.userId = 'cashier-a';
    const previousOperatorSale = {
      id: 'sale-owned-by-cashier-a',
      createdAt: '2026-12-01T10:00:00Z',
      operatorId: 'cashier-a',
      request: { shiftId: 'shift-a', lines: [{ productId: 'product-a', quantity: 1 }], payments: [{ method: 'Cash', amount: 100 }] }
    } as QueuedPosSale;
    await enqueuePosSale(previousOperatorSale);

    const view = render(<MemoryRouter><PosPage /></MemoryRouter>);

    expect(await screen.findByRole('status')).toHaveTextContent('۱ فروش در صف همگام‌سازی است.');
    auth.userId = 'cashier-b';
    vi.stubGlobal('navigator', Object.create(window.navigator, { onLine: { configurable: true, value: true } }));
    view.rerender(<MemoryRouter><PosPage /></MemoryRouter>);

    expect(await screen.findByRole('status')).toHaveTextContent('برخی فروش‌های صف برای اپراتور فعلی قابل همگام‌سازی نیستند.');
    expect(screen.getByRole('status')).not.toHaveTextContent('۱ فروش در صف همگام‌سازی است.');

    expect(api.post).not.toHaveBeenCalledWith('api/pos/sales', expect.anything(), expect.anything());
    await expect(listQueuedPosSales()).resolves.toEqual([previousOperatorSale]);

    auth.userId = 'cashier-a';
    view.rerender(<MemoryRouter><PosPage /></MemoryRouter>);
    await waitFor(() => expect(api.post).toHaveBeenCalledWith('api/pos/sales', previousOperatorSale.request,
      { auth: true, idempotencyKey: previousOperatorSale.id }));
    await expect(listQueuedPosSales()).resolves.toEqual([]);
  });
});
