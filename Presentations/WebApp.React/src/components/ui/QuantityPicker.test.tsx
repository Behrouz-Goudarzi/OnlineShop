import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { useState } from 'react';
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

  it('explains when the quantity reaches the configured maximum', () => {
    const onChange = vi.fn();
    const policy = { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 10 };
    function ControlledPicker() {
      const [value, setValue] = useState(9);
      return <QuantityPicker value={value} onChange={(next) => { onChange(next); setValue(next); }} policy={policy} label="Quantity" />;
    }
    render(<ControlledPicker />);

    const group = screen.getByRole('group', { name: 'Quantity' });
    const buttons = within(group).getAllByRole('button');
    const input = within(group).getByRole('spinbutton') as HTMLInputElement;
    fireEvent.click(buttons[1]!);

    expect(input.value).toBe('10');
    expect(buttons[1]?.hasAttribute('disabled')).toBe(true);
    fireEvent.click(buttons[1]!);
    expect(input.value).toBe('10');
    expect(onChange.mock.calls).toEqual([[10]]);
    expect(screen.getByRole('status').textContent).toMatch(/حداکثر مقدار مجاز/);
  });
});
