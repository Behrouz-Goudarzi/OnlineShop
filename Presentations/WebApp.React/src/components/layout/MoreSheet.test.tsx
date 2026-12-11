import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { MoreSheet } from './MoreSheet';

vi.mock('../../state/CartProvider', () => ({ useCart: () => ({ itemCount: 0 }) }));
vi.mock('../../hooks/useAsync', () => ({ useAsync: () => ({ data: [], loading: false, error: null, reload: vi.fn() }) }));

describe('MoreSheet', () => {
  afterEach(cleanup);

  it('keeps reverse tabbing inside the sheet from its initial focus', () => {
    render(<MemoryRouter><MoreSheet links={[]} onClose={vi.fn()} /></MemoryRouter>);
    const dialog = screen.getByRole('dialog');
    expect(document.activeElement).toBe(dialog);
    fireEvent.keyDown(dialog, { key: 'Tab', shiftKey: true });
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'بستن' }));
    fireEvent.keyDown(document.activeElement!, { key: 'Tab' });
    expect(document.activeElement).toBe(dialog.querySelector('a[href="/cart"]'));
  });

  it('follows a short downward pull and springs back without closing', () => {
    const onClose = vi.fn();
    render(<MemoryRouter><MoreSheet links={[]} onClose={onClose} /></MemoryRouter>);
    const handle = screen.getByRole('dialog').querySelector('.sheet-handle')!;
    fireEvent.pointerDown(handle, { pointerId: 3, clientY: 10 });
    fireEvent.pointerMove(handle, { pointerId: 3, clientY: 64 });
    expect(screen.getByRole('dialog').getAttribute('style')).toContain('54px');
    fireEvent.pointerUp(handle, { pointerId: 3, clientY: 64 });
    expect(screen.getByRole('dialog').getAttribute('style')).toContain('0px');
    expect(onClose).not.toHaveBeenCalled();
  });

  it('closes after a deliberate downward pull or the visible close button', () => {
    const onClose = vi.fn();
    render(<MemoryRouter><MoreSheet links={[]} onClose={onClose} /></MemoryRouter>);
    const handle = screen.getByRole('dialog').querySelector('.sheet-handle')!;
    fireEvent.pointerDown(handle, { pointerId: 4, clientY: 10 });
    fireEvent.pointerMove(handle, { pointerId: 4, clientY: 120 });
    fireEvent.pointerUp(handle, { pointerId: 4, clientY: 120 });
    expect(onClose).toHaveBeenCalledOnce();
    fireEvent.click(screen.getByRole('button', { name: 'بستن' }));
    expect(onClose).toHaveBeenCalledTimes(2);
  });
});
