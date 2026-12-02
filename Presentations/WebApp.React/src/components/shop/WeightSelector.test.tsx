import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { WeightSelector } from './WeightSelector';

describe('WeightSelector', () => {
  afterEach(cleanup);

  it('automatically switches grams to kilograms at 1000 g without offering a unit choice', () => {
    const props = { value: 1000, onChange: vi.fn(), policy: { byWeight: true, minimumQuantity: 250, step: 250, maximumQuantity: 5000 }, unitPrice: 120000, label: 'مقدار سفارش' };
    render(<WeightSelector {...props} />);
    expect(screen.getByRole('status', { name: 'مقدار سفارش به کیلوگرم' }).textContent).toBe('۱');
    expect(screen.queryByRole('group', { name: 'واحد نمایش مقدار' })).toBeNull();
  });

  it('keeps sub-kilogram amounts in grams', () => {
    render(<WeightSelector value={750} onChange={vi.fn()} policy={{ byWeight: true, minimumQuantity: 250, step: 250, maximumQuantity: 5000 }} unitPrice={120000} label="مقدار سفارش" />);
    expect(screen.getByRole('status', { name: 'مقدار سفارش به گرم' }).textContent).toBe('۷۵۰');
  });
});
