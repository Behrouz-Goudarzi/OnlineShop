import { useState } from 'react';
import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { DatePicker } from './DatePicker';

function ControlledDatePicker({
  initialValue = '2026-01-15',
  onValueChange = () => {}
}: {
  initialValue?: string;
  onValueChange?: (value: string) => void;
}) {
  const [value, setValue] = useState(initialValue);

  return (
    <DatePicker
      label="Optional date"
      value={value}
      onChange={(nextValue) => {
        setValue(nextValue);
        onValueChange(nextValue);
      }}
      presets={[]}
    />
  );
}

describe('DatePicker keyboard month navigation', () => {
  it('keeps focus on the native date input when a month-navigation key is dispatched', () => {
    // JSDOM cannot open or drive the browser-owned calendar popup; this only checks component focus.
    render(<DatePicker label="Date" value="2026-01-15" onChange={() => {}} presets={[]} />);
    const input = screen.getByLabelText('Date');
    input.focus();

    fireEvent.keyDown(input, { key: 'PageDown' });

    expect(document.activeElement).toBe(input);
  });
});

describe('DatePicker optional date clearing', () => {
  it('keeps an emptied optional input empty instead of replacing it with today', () => {
    render(<ControlledDatePicker />);
    const input = screen.getByLabelText('Optional date');

    fireEvent.change(input, { target: { value: '' } });

    expect(input).toHaveValue('');
    expect(screen.queryByText(/Ø´Ù…Ø³ÛŒ/)).not.toBeInTheDocument();
  });
});

describe('DatePicker ISO value and display roundtrip', () => {
  it('keeps the ISO day on input and onChange while both calendar labels show that same day', () => {
    const onValueChange = vi.fn();
    const { container } = render(
      <ControlledDatePicker initialValue="2024-02-29" onValueChange={onValueChange} />
    );
    const input = screen.getByLabelText('Optional date');
    const readout = () => container.querySelector('.ds-datepicker__readout')?.textContent ?? '';
    const expectedLabel = (iso: string, calendar: 'persian' | 'gregory') =>
      new Intl.DateTimeFormat(`fa-IR-u-ca-${calendar}`, {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        timeZone: 'UTC'
      }).format(new Date(`${iso}T12:00:00.000Z`));

    expect(input).toHaveValue('2024-02-29');
    expect(readout()).toContain(expectedLabel('2024-02-29', 'persian'));
    expect(readout()).toContain(expectedLabel('2024-02-29', 'gregory'));

    fireEvent.change(input, { target: { value: '2024-03-01' } });

    expect(onValueChange).toHaveBeenCalledWith('2024-03-01');
    expect(input).toHaveValue('2024-03-01');
    expect(readout()).toContain(expectedLabel('2024-03-01', 'persian'));
    expect(readout()).toContain(expectedLabel('2024-03-01', 'gregory'));
  });
});
