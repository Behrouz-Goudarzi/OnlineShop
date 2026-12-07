import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createMemoryRouter, RouterProvider, useLocation } from 'react-router-dom';
import type { CartLine, CartSnapshot, Product } from '../api/types';
import { CartProvider } from '../state/CartProvider';
import { CartPage } from './CartPage';

const actions = vi.hoisted(() => ({ getCart: vi.fn(), addItem: vi.fn(), setQuantity: vi.fn(), removeItem: vi.fn() }));
const cartIdentity = vi.hoisted(() => ({ getCartId: vi.fn() }));
const queue = vi.hoisted(() => ({
  countQueuedCartAdds: vi.fn(), enqueueCartAdd: vi.fn(), listQueuedCartAdds: vi.fn(),
  markQueuedCartAddRejected: vi.fn(), removeQueuedCartAdd: vi.fn(), requestCartQueueSync: vi.fn(),
}));

vi.mock('../api/resources/cart/actions/getCart', () => ({ getCart: actions.getCart }));
vi.mock('../api/resources/cart/actions/addItem', () => ({ addItem: actions.addItem }));
vi.mock('../api/resources/cart/actions/setQuantity', () => ({ setQuantity: actions.setQuantity }));
vi.mock('../api/resources/cart/actions/removeItem', () => ({ removeItem: actions.removeItem }));
vi.mock('../api/cartId', () => ({ getCartId: cartIdentity.getCartId }));
vi.mock('../pwa/cartQueue', () => queue);
vi.mock('../auth/AuthProvider', () => ({ useAuth: () => ({ isAuthenticated: false }) }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));
vi.mock('../components/shop/CouponField', () => ({ CouponField: () => null }));
vi.mock('../components/shop/sales/FreeShippingProgress', () => ({ FreeShippingProgress: () => null }));
vi.mock('../components/ui/StepProgress', () => ({ StepProgress: () => null }));

const emptyCart: CartSnapshot = { items: [], subtotal: 0, deliveryFee: 0, discount: 0, total: 0, currency: 'IRR' };
const cartProduct: Product = {
  id: 'product-rice', name: 'برنج محلی', categoryId: 'category-rice', unit: 'بسته', price: 45000,
  currency: 'IRR', imageUrl: '', description: '', available: true,
  quantityPolicy: { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 10 },
};
const onlyLine: CartLine = {
  id: 'line-rice', product: cartProduct, quantity: 1, lineTotal: 45000, discount: 0, discountPercent: 0,
};
const oneItemCart: CartSnapshot = { ...emptyCart, items: [onlyLine], subtotal: 45000, total: 45000 };
const twoItemCart: CartSnapshot = {
  ...emptyCart,
  items: [
    { ...onlyLine, id: 'line-rice-A', product: { ...cartProduct, id: 'product-rice-A', name: 'برنج A' } },
    { ...onlyLine, id: 'line-tea-B', product: { ...cartProduct, id: 'product-tea-B', name: 'چای B' }, lineTotal: 12000 },
  ],
  subtotal: 57000,
  total: 57000,
};

function RouteLocation() {
  return <output data-testid="route-location">{useLocation().pathname}</output>;
}

describe('CartPage empty-cart continuation', () => {
  beforeEach(() => {
    actions.getCart.mockReset().mockResolvedValue(oneItemCart);
    actions.addItem.mockReset();
    actions.setQuantity.mockReset();
    actions.removeItem.mockReset().mockResolvedValue(emptyCart);
    cartIdentity.getCartId.mockReturnValue('cart-empty-transition');
    queue.countQueuedCartAdds.mockReset().mockResolvedValue(0);
    queue.enqueueCartAdd.mockReset().mockResolvedValue(0);
    queue.listQueuedCartAdds.mockReset().mockResolvedValue([]);
    queue.markQueuedCartAddRejected.mockReset();
    queue.removeQueuedCartAdd.mockReset();
    queue.requestCartQueueSync.mockReset().mockResolvedValue(false);
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
  });

  afterEach(() => {
    cleanup();
    Object.defineProperty(navigator, 'onLine', { configurable: true, value: true });
  });

  it('offers a valid continue-shopping route after removing the only item', async () => {
    const router = createMemoryRouter([
      { path: '/cart', element: <CartPage /> },
      { path: '/search', element: <RouteLocation /> },
    ], { initialEntries: ['/cart'] });

    render(<CartProvider><RouterProvider router={router} /></CartProvider>);

    expect(await screen.findByRole('link', { name: 'برنج محلی' })).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'حذف برنج محلی از سبد' }));

    expect(await screen.findByText('سبد خرید شما خالی است.')).toBeTruthy();
    await waitFor(() => expect(actions.removeItem).toHaveBeenCalledWith('line-rice', 'cart-empty-transition'));
    expect(screen.queryByRole('link', { name: 'برنج محلی' })).toBeNull();

    const continueShopping = screen.getByRole('link', { name: 'ادامه خرید' });
    expect((continueShopping as HTMLAnchorElement).getAttribute('href')).toBe('/search');
    expect((continueShopping as HTMLAnchorElement).hasAttribute('aria-disabled')).toBe(false);
    fireEvent.click(continueShopping);
    await waitFor(() => expect(screen.getByTestId('route-location').textContent).toBe('/search'));
  });

  it('keeps a failed quantity change message beside only the row that changed', async () => {
    actions.getCart.mockReset().mockResolvedValue(twoItemCart);
    actions.setQuantity.mockRejectedValueOnce(new Error('quantity update failed'));
    const router = createMemoryRouter([{ path: '/cart', element: <CartPage /> }], { initialEntries: ['/cart'] });

    render(<CartProvider><RouterProvider router={router} /></CartProvider>);

    expect(await screen.findByRole('link', { name: 'برنج A' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'چای B' })).toBeTruthy();

    const rowA = screen.getByRole('link', { name: 'برنج A' }).closest('li');
    const rowB = screen.getByRole('link', { name: 'چای B' }).closest('li');
    if (!rowA || !rowB) throw new Error('Both cart item rows must be rendered.');
    const rowActions = within(rowA);

    fireEvent.click(rowActions.getByRole('button', { name: 'افزایش برنج A' }));

    await waitFor(() => expect(actions.setQuantity).toHaveBeenCalledWith('line-rice-A', 2, 'cart-empty-transition'));
    expect(actions.setQuantity).toHaveBeenCalledTimes(1);
    expect(await rowActions.findByText('تغییر مقدار انجام نشد؛ دوباره تلاش کنید.', { selector: '[role="status"]' })).toBeTruthy();
    expect(within(rowB).queryByText('تغییر مقدار انجام نشد؛ دوباره تلاش کنید.')).toBeNull();
    expect(within(within(rowB).getByRole('group', { name: 'مقدار چای B' })).getByText('۱ بسته')).toBeTruthy();
  });

  it('shows the requested quantity while pending and then the accepted cart quantity', async () => {
    actions.getCart.mockReset().mockResolvedValue(twoItemCart);
    let resolveUpdate!: (snapshot: CartSnapshot) => void;
    actions.setQuantity.mockReturnValueOnce(new Promise<CartSnapshot>((resolve) => { resolveUpdate = resolve; }));
    const router = createMemoryRouter([{ path: '/cart', element: <CartPage /> }], { initialEntries: ['/cart'] });

    render(<CartProvider><RouterProvider router={router} /></CartProvider>);

    expect(await screen.findByRole('link', { name: 'برنج A' })).toBeTruthy();
    const rowA = screen.getByRole('link', { name: 'برنج A' }).closest('li');
    const rowB = screen.getByRole('link', { name: 'چای B' }).closest('li');
    if (!rowA || !rowB) throw new Error('Both cart item rows must be rendered.');
    const rowActions = within(rowA);
    const increaseA = rowActions.getByRole('button', { name: 'افزایش برنج A' });

    fireEvent.click(increaseA);
    await waitFor(() => expect(actions.setQuantity).toHaveBeenCalledWith('line-rice-A', 2, 'cart-empty-transition'));

    expect(await rowActions.findByText(/۲.*در انتظار تأیید/)).toBeTruthy();
    expect(within(rowB).queryByText(/در انتظار تأیید/)).toBeNull();
    expect(increaseA.hasAttribute('disabled')).toBe(true);
    fireEvent.click(increaseA);
    expect(actions.setQuantity).toHaveBeenCalledTimes(1);

    const acceptedCart: CartSnapshot = {
      ...twoItemCart,
      items: [
        { ...twoItemCart.items[0]!, quantity: 3, lineTotal: 135000 },
        twoItemCart.items[1]!,
      ],
      subtotal: 147000,
      total: 147000,
    };
    resolveUpdate(acceptedCart);

    await waitFor(() => expect(rowActions.getByRole('button', { name: 'افزایش برنج A' }).hasAttribute('disabled')).toBe(false));
    expect(rowActions.queryByText(/در انتظار تأیید/)).toBeNull();
    expect(within(rowActions.getByRole('group', { name: 'مقدار برنج A' })).getByText('۳ بسته')).toBeTruthy();
    expect(within(rowB).getByRole('group', { name: 'مقدار چای B' })).toBeTruthy();
    expect(within(within(rowB).getByRole('group', { name: 'مقدار چای B' })).getByText('۱ بسته')).toBeTruthy();
  });
});
