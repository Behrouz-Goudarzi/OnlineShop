import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { QuantityPicker } from './QuantityPicker';

describe('QuantityPicker manual input', () => {
  afterEach(cleanup);

  it('ignores an empty draft on blur and still commits a later valid edit', () => {
    const onChange = vi.fn();
    const { container } = render(
      <QuantityPicker
        value={5}
        onChange={onChange}
        policy={{ byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 }}
        label="Quantity"
      />
    );
    const input = screen.getByRole('spinbutton') as HTMLInputElement;

    fireEvent.change(input, { target: { value: '' } });
    fireEvent.blur(input);

    expect(onChange.mock.calls).toEqual([]);
    expect(input.value).toBe('5');
    expect(input.value).not.toContain('NaN');
    expect(container.textContent).not.toContain('NaN');

    fireEvent.change(input, { target: { value: '7' } });
    fireEvent.blur(input);

    expect(onChange.mock.calls).toEqual([[7]]);
    expect(onChange.mock.calls.flat().every(Number.isFinite)).toBe(true);
  });

  it('ignores a negative draft on blur and still commits a later valid edit', () => {
    const onChange = vi.fn();
    const { container } = render(
      <QuantityPicker
        value={5}
        onChange={onChange}
        policy={{ byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 20 }}
        label="Quantity"
      />
    );
    const input = screen.getByRole('spinbutton') as HTMLInputElement;

    fireEvent.change(input, { target: { value: '-2' } });
    fireEvent.blur(input);

    expect(onChange.mock.calls).toEqual([]);
    expect(input.value).toBe('5');
    expect(input.value).not.toContain('NaN');
    expect(container.textContent).not.toContain('NaN');

    fireEvent.change(input, { target: { value: '7' } });
    fireEvent.blur(input);

    expect(onChange.mock.calls).toEqual([[7]]);
    expect(onChange.mock.calls.flat().every(Number.isFinite)).toBe(true);
  });
});
