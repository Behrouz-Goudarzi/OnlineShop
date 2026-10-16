const storageKey = 'storefront-theme';
const supported = new Set(['light', 'dark', 'system']);
const systemTheme = window.matchMedia('(prefers-color-scheme: dark)');
let preference = 'system';
try {
    const stored = window.localStorage.getItem(storageKey);
    if (supported.has(stored)) preference = stored;
} catch { /* Storage may be unavailable; theme switching still works in memory. */ }

function applyTheme() {
    const theme = preference === 'system' ? (systemTheme.matches ? 'dark' : 'light') : preference;
    document.documentElement.dataset.theme = theme;
    document.documentElement.dataset.themePreference = preference;
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme === 'dark' ? '#101b23' : '#eaf0ed');
}
export function getThemePreference() { return preference; }
export function setThemePreference(theme) {
    if (!supported.has(theme)) throw new TypeError('Unsupported theme.');
    preference = theme;
    try { window.localStorage.setItem(storageKey, theme); } catch { /* Optional persistence. */ }
    applyTheme();
}
export function closePicker(picker) {
    picker.open = false;
    picker.querySelector('summary')?.focus();
}
systemTheme.addEventListener('change', () => { if (preference === 'system') applyTheme(); });
applyTheme();
