(() => {
  let theme = 'system';
  try {
    theme = localStorage.getItem('storefront-theme') || 'system';
  } catch {
    // Storage can be blocked; fall back to the system preference.
  }
  if (!['light', 'dark', 'system'].includes(theme)) theme = 'system';
  document.documentElement.dataset.theme =
    theme === 'system'
      ? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light')
      : theme;
})();
