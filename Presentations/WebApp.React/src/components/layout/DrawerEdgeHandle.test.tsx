import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { DrawerEdgeHandle } from './DrawerEdgeHandle';

describe('DrawerEdgeHandle', () => {
  afterEach(cleanup);
  it('opens after an inward drag from the physical right edge', () => {
    const onOpen = vi.fn();
    render(<DrawerEdgeHandle onOpen={onOpen} />);
    const handle = screen.getByRole('button', { name: 'کشیدن به چپ برای باز کردن منو' });

    fireEvent.pointerDown(handle, { pointerId: 1, pointerType: 'touch', clientX: 390 });
    fireEvent.pointerUp(handle, { pointerId: 1, pointerType: 'touch', clientX: 320 });

    expect(onOpen).toHaveBeenCalledOnce();
  });

  it('supports keyboard activation', () => {
    const onOpen = vi.fn();
    render(<DrawerEdgeHandle onOpen={onOpen} />);

    fireEvent.click(screen.getByRole('button', { name: 'کشیدن به چپ برای باز کردن منو' }), { detail: 0 });

    expect(onOpen).toHaveBeenCalledOnce();
  });
});
