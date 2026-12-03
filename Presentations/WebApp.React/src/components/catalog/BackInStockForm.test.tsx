import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const subscribe = vi.hoisted(() => vi.fn());
vi.mock('../../api/resources/catalog/actions/subscribeBackInStock', () => ({ subscribeBackInStock: subscribe }));

import { BackInStockForm } from './BackInStockForm';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((complete, fail) => { resolve = complete; reject = fail; });
  return { promise, resolve, reject };
}

describe('BackInStockForm', () => {
  beforeEach(() => subscribe.mockReset());
  afterEach(cleanup);

  it('sends only once when the same pending notification form is submitted twice', async () => {
    const response = deferred<void>();
    subscribe.mockReturnValue(response.promise);
    render(<BackInStockForm productId="product-1" />);
    fireEvent.change(screen.getByLabelText(/هنگام موجود شدن/), { target: { value: 'shopper@example.test' } });
    const form = screen.getByLabelText(/هنگام موجود شدن/).closest('form');
    expect(form).not.toBeNull();

    fireEvent.submit(form!);
    fireEvent.submit(form!);

    expect(subscribe).toHaveBeenCalledTimes(1);
    expect(subscribe).toHaveBeenCalledWith('product-1', 'shopper@example.test');
    response.resolve();
    expect((await screen.findByRole('status')).textContent).toContain('ثبت شد.');
  });

  it('allows a deliberate retry after a failed notification request settles', async () => {
    subscribe.mockRejectedValueOnce(new Error('Try again.')).mockResolvedValueOnce(undefined);
    render(<BackInStockForm productId="product-1" />);
    fireEvent.change(screen.getByLabelText(/هنگام موجود شدن/), { target: { value: 'shopper@example.test' } });
    const form = screen.getByLabelText(/هنگام موجود شدن/).closest('form')!;

    fireEvent.submit(form);
    expect((await screen.findByRole('alert')).textContent).toContain('Try again.');
    fireEvent.submit(form);

    expect((await screen.findByRole('status')).textContent).toContain('ثبت شد.');
    expect(subscribe).toHaveBeenCalledTimes(2);
  });

  it('does not show an old product result on the form for a newly viewed product', async () => {
    const response = deferred<void>();
    subscribe.mockReturnValue(response.promise);
    function KeyedForm({ productId }: { productId: string }) {
      return <BackInStockForm key={productId} productId={productId} />;
    }
    const view = render(<KeyedForm productId="product-old" />);
    fireEvent.change(screen.getByLabelText(/هنگام موجود شدن/), { target: { value: 'old@example.test' } });
    fireEvent.submit(screen.getByLabelText(/هنگام موجود شدن/).closest('form')!);

    view.rerender(<KeyedForm productId="product-new" />);
    fireEvent.change(screen.getByLabelText(/هنگام موجود شدن/), { target: { value: 'new@example.test' } });
    response.resolve();

    await waitFor(() => expect(subscribe).toHaveBeenCalledTimes(1));
    expect(screen.queryByRole('status')).toBeNull();
    expect((screen.getByLabelText(/هنگام موجود شدن/) as HTMLInputElement).value).toBe('new@example.test');
    expect(subscribe).toHaveBeenCalledWith('product-old', 'old@example.test');
  });
});
