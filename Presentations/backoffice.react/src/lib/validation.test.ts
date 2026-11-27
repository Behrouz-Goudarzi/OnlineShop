import { describe, expect, it } from 'vitest';
import { isEmail, isHttpUrl, isStrongEnoughPassword, safeInternalPath } from './validation';

describe('validation', () => {
  it('accepts only internal redirect paths', () => {
    expect(safeInternalPath('/orders?page=2')).toBe('/orders?page=2');
    expect(safeInternalPath('//evil.example')).toBeNull();
    expect(safeInternalPath('https://evil.example')).toBeNull();
    expect(safeInternalPath('/\\evil')).toBeNull();
  });

  it('rejects non-http URL schemes', () => {
    expect(isHttpUrl('https://example.com/a')).toBe(true);
    expect(isHttpUrl('http://localhost:5174/a')).toBe(true);
    expect(isHttpUrl('javascript:alert(1)')).toBe(false);
    expect(isHttpUrl('data:text/html,hello')).toBe(false);
  });

  it('checks email and password shape', () => {
    expect(isEmail('admin@example.com')).toBe(true);
    expect(isEmail('admin@')).toBe(false);
    expect(isStrongEnoughPassword('abc12345')).toBe(true);
    expect(isStrongEnoughPassword('12345678')).toBe(false);
  });
});
