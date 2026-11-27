import { describe, expect, it } from 'vitest';
import { quantityError } from './orderDraft';

describe('quantityError', () => {
  it('accepts a quantity that follows the product minimum and increment', () => {
    expect(quantityError(1000, 250, 250)).toBeNull();
  });

  it('rejects fractional quantities because the API requires whole numbers', () => {
    expect(quantityError(1.5, 1, 1)).toContain('عدد صحیح');
  });

  it('rejects a quantity below the product minimum', () => {
    expect(quantityError(100, 250, 250)).toContain('حداقل');
  });

  it('rejects a quantity that is off the increment grid', () => {
    expect(quantityError(1100, 250, 250)).toContain('گام');
  });
});
