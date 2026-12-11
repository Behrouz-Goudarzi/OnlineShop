import { describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../api/config';
import { mediaUrl } from './mediaUrl';

describe('mediaUrl', () => {
  it('resolves API-rooted upload paths against the API origin', () => {
    expect(mediaUrl('/Uploads/category.png')).toBe(`${API_BASE_URL}/Uploads/category.png`);
  });

  it('keeps absolute API upload URLs unchanged', () => {
    expect(mediaUrl('https://api.example.test/Uploads/product.webp')).toBe('https://api.example.test/Uploads/product.webp');
  });

  it('returns no source for an empty URL', () => {
    expect(mediaUrl('  ')).toBeUndefined();
  });
});
