import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { ShippingOptionsSnapshot } from '../api/types';

const state = vi.hoisted(() => ({
  asyncCall: 0,
  useRealAsync: false,
  authenticated: false,
  createAddress: vi.fn(),
  placeGuestOrder: vi.fn(),
  startPayment: vi.fn(),
  refreshCart: vi.fn(),
  listShippingOptions: vi.fn(),
  quoteCheckout: vi.fn(),
  listPaymentChannels: vi.fn()
}));

vi.mock('../hooks/useAsync', async (importOriginal) => {
  const actual = await importOriginal<typeof import('../hooks/useAsync')>();
  return {
    ...actual,
    useAsync: (...args: Parameters<typeof actual.useAsync>) => {
      if (state.useRealAsync) return actual.useAsync(...args);
      const index = state.asyncCall++ % 5;
      const reload = vi.fn();
      const delivery = {
        zoneId: 'zone-1',
        methods: [{ id: 'method-1', name: 'ارسال عادی', fee: 0 }],
        slots: [{ id: 'slot-1', name: 'بازهٔ فردا', date: '2026-12-04', remaining: 4 }]
      };
      if (index === 0) return { data: [{ id: 'channel-1', kind: 'OnlineGateway', name: 'درگاه', kindTitle: 'آنلاین' }], loading: false, error: null, reload };
      if (index === 1) return { data: [], loading: false, error: null, reload };
      if (index === 2) return { data: { delivery }, loading: false, error: null, reload };
      if (index === 3) return { data: delivery, loading: false, error: null, reload };
      return { data: { subtotal: 1000, discount: 0, tax: 0, shipping: 0, total: 1000, warnings: [] }, loading: false, error: null, reload };
    }
  };
});
vi.mock('../auth/AuthProvider', () => ({ useAuth: () => ({ isAuthenticated: state.authenticated, status: 'authenticated' }) }));
vi.mock('../state/CartProvider', () => ({
  useCart: () => ({
    cart: {
      items: [{ product: { id: 'product-1', name: 'کالا', price: 1000 }, quantity: 1 }],
      subtotal: 1000, discount: 0, total: 1000, currency: 'IRR'
    },
    refresh: state.refreshCart,
    coupon: null,
    setCoupon: vi.fn()
  })
}));
vi.mock('../state/SiteProvider', () => ({ useSite: () => ({ settings: {} }) }));
vi.mock('../api/resources/addresses/actions/createAddress', () => ({ createAddress: state.createAddress }));
vi.mock('../api/resources/checkout/actions/placeGuestOrder', () => ({ placeGuestOrder: state.placeGuestOrder }));
vi.mock('../api/resources/payments/actions/startPayment', () => ({ startPayment: state.startPayment }));
vi.mock('../api/resources/shipping/actions/listShippingOptions', () => ({ listShippingOptions: state.listShippingOptions }));
vi.mock('../api/resources/checkout/actions/quoteCheckout', () => ({ quoteCheckout: state.quoteCheckout }));
vi.mock('../api/resources/payments/actions/listPaymentChannels', () => ({ listPaymentChannels: state.listPaymentChannels }));

import { CheckoutPage } from './CheckoutPage';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((complete, fail) => { resolve = complete; reject = fail; });
  return { promise, resolve, reject };
}

describe('CheckoutPage write actions', () => {
  beforeEach(() => {
    state.asyncCall = 0;
    state.useRealAsync = false;
    state.authenticated = false;
    state.createAddress.mockReset();
    state.placeGuestOrder.mockReset();
    state.startPayment.mockReset();
    state.refreshCart.mockReset().mockResolvedValue(undefined);
    state.listShippingOptions.mockReset();
    state.quoteCheckout.mockReset().mockResolvedValue({ subtotal: 1000, discount: 0, tax: 0, shipping: 0, total: 1000, warnings: [] });
    state.listPaymentChannels.mockReset().mockResolvedValue([{ id: 'channel-1', kind: 'OnlineGateway', name: 'درگاه', kindTitle: 'آنلاین' }]);
  });
  afterEach(cleanup);

  it('keeps a repeated submit from creating another order while the first request is pending', async () => {
    const created = deferred<never>();
    state.placeGuestOrder.mockReturnValue(created.promise);
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    const fields: Record<string, string> = {
      'نام تحویل‌گیرنده': 'خریدار آزمایشی',
      'شمارهٔ تماس': '09120000000',
      'استان': 'تهران',
      'شهر': 'تهران',
      'کد پستی': '1234567890',
      'نشانی کامل': 'نشانی آزمایشی'
    };
    for (const [label, value] of Object.entries(fields))
      fireEvent.change(screen.getByLabelText(label), { target: { value } });
    const submit = await screen.findByRole('button', { name: 'ثبت نهایی سفارش' });

    fireEvent.click(submit);
    fireEvent.click(submit);

    await waitFor(() => expect(state.placeGuestOrder).toHaveBeenCalledTimes(1));
    expect((submit as HTMLButtonElement).disabled).toBe(true);
  });

  it('keeps Enter from creating a second order while the first checkout submit is pending', async () => {
    const created = deferred<{ id: string; orderNumber: string; status: string; total: number; currency: string }>();
    state.placeGuestOrder.mockReturnValue(created.promise);
    state.startPayment.mockRejectedValueOnce(new Error('Local payment mock failure.'));
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    const fields: Record<string, string> = {
      'نام تحویل‌گیرنده': 'خریدار آزمایشی',
      'شمارهٔ تماس': '09120000000',
      'استان': 'تهران',
      'شهر': 'تهران',
      'کد پستی': '1234567890',
      'نشانی کامل': 'نشانی آزمایشی'
    };
    for (const [label, value] of Object.entries(fields))
      fireEvent.change(screen.getByLabelText(label), { target: { value } });

    const focusedField = screen.getByLabelText('نام تحویل‌گیرنده') as HTMLInputElement;
    focusedField.focus();
    const form = focusedField.form;
    expect(form).toBeTruthy();
    fireEvent.keyDown(focusedField, { key: 'Enter', code: 'Enter', charCode: 13 });
    form!.requestSubmit();
    await waitFor(() => expect(state.placeGuestOrder).toHaveBeenCalledTimes(1));

    fireEvent.keyDown(focusedField, { key: 'Enter', code: 'Enter', charCode: 13 });
    form!.requestSubmit();
    expect(state.placeGuestOrder).toHaveBeenCalledTimes(1);

    created.resolve({ id: 'order-enter-1', orderNumber: 'ORD-100001', status: 'PendingPayment', total: 1000, currency: 'IRR' });
    expect(await screen.findByText('ORD-100001')).toBeTruthy();
    expect(state.placeGuestOrder).toHaveBeenCalledTimes(1);
  });

  it('focuses each missing address field in order and associates its required-field error', async () => {
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    for (const [label, value] of Object.entries({
      'استان': 'تهران',
      'شهر': 'تهران',
      'کد پستی': '1234567890',
      'نشانی کامل': 'نشانی آزمایشی'
    })) {
      fireEvent.change(screen.getByLabelText(label), { target: { value } });
    }

    const name = screen.getByLabelText('نام تحویل‌گیرنده') as HTMLInputElement;
    const phone = screen.getByLabelText('شمارهٔ تماس') as HTMLInputElement;
    fireEvent.click(await screen.findByRole('button', { name: 'ثبت نهایی سفارش' }));

    await waitFor(() => expect(document.activeElement).toBe(name));
    expect(name.getAttribute('aria-describedby')).toContain(name.id + '-error');
    expect(name.closest('.field')?.querySelector('[role="alert"]')?.textContent).toBe('این فیلد الزامی است.');
    expect(state.placeGuestOrder).not.toHaveBeenCalled();

    fireEvent.change(name, { target: { value: 'خریدار آزمایشی' } });
    fireEvent.click(screen.getByRole('button', { name: 'ثبت نهایی سفارش' }));

    await waitFor(() => expect(document.activeElement).toBe(phone));
    expect(phone.getAttribute('aria-describedby')).toContain(phone.id + '-error');
    expect(phone.closest('.field')?.querySelector('[role="alert"]')?.textContent).toBe('این فیلد الزامی است.');
    expect(state.placeGuestOrder).not.toHaveBeenCalled();
  });

  it('keeps the new destination options after an older shipping response arrives late', async () => {
    state.useRealAsync = true;
    const responseA = deferred<ShippingOptionsSnapshot>();
    const responseB = deferred<ShippingOptionsSnapshot>();
    state.listShippingOptions.mockImplementation((city: string) => city === 'تهران A' ? responseA.promise : responseB.promise);
    state.quoteCheckout.mockResolvedValue({
      subtotal: 1000, discount: 0, tax: 0, shipping: 0, total: 1000, warnings: [],
      shippingMethods: [], deliverySlots: [], lines: []
    });
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);

    const city = screen.getByLabelText('شهر');
    fireEvent.change(city, { target: { value: 'تهران A' } });
    await waitFor(() => expect(state.listShippingOptions).toHaveBeenCalledWith('تهران A', 1000, expect.any(AbortSignal)));
    fireEvent.change(city, { target: { value: 'تهران B' } });
    await waitFor(() => expect(state.listShippingOptions).toHaveBeenCalledWith('تهران B', 1000, expect.any(AbortSignal)));

    await act(async () => responseB.resolve({
      zoneId: 'zone-B',
      methods: [{ id: 'method-B', name: 'ارسال ویژهٔ مقصد B', fee: 0 }],
      slots: [{ id: 'slot-B', name: 'بازهٔ B', date: '2026-12-12', remaining: 4 }]
    }));
    const optionB = await screen.findByRole('radio', { name: /ارسال ویژهٔ مقصد B/ });
    fireEvent.click(optionB);
    expect((optionB as HTMLInputElement).checked).toBe(true);

    await act(async () => responseA.resolve({
      zoneId: 'zone-A',
      methods: [{ id: 'method-A', name: 'ارسال ویژهٔ مقصد A', fee: 0 }],
      slots: [{ id: 'slot-A', name: 'بازهٔ A', date: '2026-12-11', remaining: 4 }]
    }));

    expect((await screen.findByRole('radio', { name: /ارسال ویژهٔ مقصد B/ }) as HTMLInputElement).checked).toBe(true);
    expect(screen.queryByRole('radio', { name: /ارسال ویژهٔ مقصد A/ })).toBeNull();
    expect(state.placeGuestOrder).not.toHaveBeenCalled();
  });

  it('does not create the same address twice while its save request is pending', async () => {
    state.authenticated = true;
    const saved = deferred<{ id: string }>();
    state.createAddress.mockReturnValue(saved.promise);
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    const fields: Record<string, string> = {
      'نام تحویل‌گیرنده': 'خریدار آزمایشی',
      'شمارهٔ تماس': '09120000000',
      'استان': 'تهران',
      'شهر': 'تهران',
      'کد پستی': '1234567890',
      'نشانی کامل': 'نشانی آزمایشی'
    };
    for (const [label, value] of Object.entries(fields))
      fireEvent.change(screen.getByLabelText(label), { target: { value } });
    const save = await screen.findByRole('button', { name: 'ذخیرهٔ آدرس' });

    fireEvent.click(save);
    fireEvent.click(save);

    await waitFor(() => expect(state.createAddress).toHaveBeenCalledTimes(1));
    expect((save as HTMLButtonElement).disabled).toBe(true);
    saved.resolve({ id: 'address-1' });
  });

  it('allows one explicit retry of the same order after a settled payment-start error', async () => {
    const order = { id: 'order-1', status: 'PendingPayment', total: 1000, currency: 'IRR' };
    const paymentAttempt = deferred<never>();
    state.placeGuestOrder.mockResolvedValue(order);
    state.startPayment.mockRejectedValueOnce(new Error('Gateway response unavailable.'))
      .mockReturnValueOnce(paymentAttempt.promise);
    render(<MemoryRouter><CheckoutPage /></MemoryRouter>);
    const fields: Record<string, string> = {
      'نام تحویل‌گیرنده': 'خریدار آزمایشی',
      'شمارهٔ تماس': '09120000000',
      'استان': 'تهران',
      'شهر': 'تهران',
      'کد پستی': '1234567890',
      'نشانی کامل': 'نشانی آزمایشی'
    };
    for (const [label, value] of Object.entries(fields))
      fireEvent.change(screen.getByLabelText(label), { target: { value } });
    fireEvent.click(await screen.findByRole('button', { name: 'ثبت نهایی سفارش' }));

    const retry = await screen.findByRole('button', { name: 'تلاش دوباره برای پرداخت' });
    fireEvent.click(retry);
    fireEvent.click(retry);
    await waitFor(() => expect(state.startPayment).toHaveBeenCalledTimes(2));
    expect(state.startPayment).toHaveBeenNthCalledWith(1, 'order-1', 'channel-1');
    expect(state.startPayment).toHaveBeenNthCalledWith(2, 'order-1', 'channel-1');
    expect(state.placeGuestOrder).toHaveBeenCalledTimes(1);
    expect(state.refreshCart).toHaveBeenCalledTimes(1);
  });
});
