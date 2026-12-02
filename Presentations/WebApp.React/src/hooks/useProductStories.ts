import { useEffect, useState } from 'react';
import type { StorySummary } from '../api/types';
import { listStoriesByProduct } from '../api/resources/stories/actions/listStoriesByProduct';

const CACHE_MS = 5 * 60 * 1000;
const cache = new Map<string, { expires: number; stories: StorySummary[] }>();
const requests = new Map<string, Promise<StorySummary[]>>();

async function load(productId: string) {
  const existing = cache.get(productId);
  if (existing && existing.expires > Date.now()) return existing.stories;
  let request = requests.get(productId);
  if (!request) {
    request = listStoriesByProduct(productId);
    requests.set(productId, request);
  }
  try {
    const stories = await request;
    cache.set(productId, { expires: Date.now() + CACHE_MS, stories });
    return stories;
  } finally {
    requests.delete(productId);
  }
}

/** Reuses a short-lived product story cache and deduplicates requests shared by cards. */
export function useProductStories(productId: string) {
  const [stories, setStories] = useState<StorySummary[]>(() => cache.get(productId)?.stories ?? []);
  useEffect(() => {
    let active = true;
    setStories(cache.get(productId)?.stories ?? []);
    void load(productId).then((next) => { if (active) setStories(next); }).catch(() => { if (active) setStories([]); });
    return () => { active = false; };
  }, [productId]);
  return stories;
}
