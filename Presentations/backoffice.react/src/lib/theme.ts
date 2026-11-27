import { useEffect, useState } from 'react';

export type ThemePreference = 'light' | 'dark' | 'system';
const THEME_KEY = 'onlineshop.backoffice.theme';

function readTheme(): ThemePreference {
  try {
    const value = window.localStorage.getItem(THEME_KEY);
    return value === 'light' || value === 'dark' || value === 'system' ? value : 'system';
  } catch {
    return 'system';
  }
}

export function applyStoredTheme(): void {
  applyTheme(readTheme());
}

function applyTheme(preference: ThemePreference): void {
  const dark = preference === 'dark'
    || (preference === 'system' && window.matchMedia('(prefers-color-scheme: dark)').matches);
  document.documentElement.dataset.theme = dark ? 'dark' : 'light';
}

export function useTheme() {
  const [preference, setPreference] = useState<ThemePreference>(readTheme);

  useEffect(() => {
    applyTheme(preference);
    try {
      window.localStorage.setItem(THEME_KEY, preference);
    } catch {
      // Appearance preference is optional.
    }

    if (preference !== 'system') return;
    const media = window.matchMedia('(prefers-color-scheme: dark)');
    const onChange = () => applyTheme('system');
    media.addEventListener('change', onChange);
    return () => media.removeEventListener('change', onChange);
  }, [preference]);

  return { preference, setPreference };
}
