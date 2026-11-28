import { useCallback, useEffect, useState } from 'react';

export interface SavedView<T> {
  name: string;
  value: T;
}

function read<T>(storageKey: string): SavedView<T>[] {
  try {
    const raw = window.localStorage.getItem(storageKey);
    if (!raw) return [];
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) return [];
    return parsed.filter(
      (item): item is SavedView<T> =>
        typeof item === 'object' && item !== null && typeof (item as SavedView<T>).name === 'string' &&
        'value' in (item as object)
    );
  } catch {
    return [];
  }
}

/**
 * Named filter sets for a list screen. They live in local storage, so a reader keeps the
 * views they built without the server storing per-user UI state.
 */
export function useSavedViews<T>(storageKey: string) {
  const [views, setViews] = useState<SavedView<T>[]>(() => read<T>(storageKey));

  useEffect(() => {
    try {
      window.localStorage.setItem(storageKey, JSON.stringify(views));
    } catch {
      // Storage can be full or blocked in a private window; the screen still works.
    }
  }, [storageKey, views]);

  const save = useCallback((name: string, value: T) => {
    const trimmed = name.trim();
    if (!trimmed) return;
    setViews((current) => [...current.filter((view) => view.name !== trimmed), { name: trimmed, value }].slice(-12));
  }, []);

  const remove = useCallback((name: string) => {
    setViews((current) => current.filter((view) => view.name !== name));
  }, []);

  return { views, save, remove };
}
