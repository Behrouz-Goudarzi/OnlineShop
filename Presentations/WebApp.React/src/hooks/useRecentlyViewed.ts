// skill: card-layout-system
// "Recently viewed" is a purely local memory: the browser keeps the last eight products the
// visitor opened so the home page can offer them again without an extra API call. It is a
// module store read through useSyncExternalStore, so the home rail and the product page agree
// without a provider in the tree.
import { useSyncExternalStore } from 'react';
import type { Product } from '../api/types';

const STORAGE_KEY = 'onlineshop.recentlyViewed';
const LIMIT = 8;

function read(): Product[] {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) return [];
    return parsed.filter(
      (item): item is Product =>
        typeof item === 'object' && item !== null && typeof (item as Product).id === 'string' && typeof (item as Product).name === 'string'
    );
  } catch {
    return [];
  }
}

let items: Product[] = read();
const listeners = new Set<() => void>();

function emit(): void {
  for (const listener of listeners) listener();
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

/** Adds a product to the front of the list, dropping an older visit of the same product. */
export function rememberProduct(product: Product): void {
  if (!product?.id) return;
  const next = [product, ...items.filter((item) => item.id !== product.id)].slice(0, LIMIT);
  if (next.length === items.length && next[0]?.id === items[0]?.id) return;
  items = next;
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(items));
  } catch {
    // A blocked storage only costs the memory; the page still works.
  }
  emit();
}

export function clearRecentlyViewed(): void {
  items = [];
  try {
    window.localStorage.removeItem(STORAGE_KEY);
  } catch {
    // ignore
  }
  emit();
}

export function useRecentlyViewed(): Product[] {
  return useSyncExternalStore(subscribe, () => items, () => items);
}
