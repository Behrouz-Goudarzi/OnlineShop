// Markdown editor helpers for the admin content form. Each call edits the textarea in
// place, restores the caret and fires an input event so Blazor picks the new value up.

function commit(el, value, start, end) {
  el.value = value;
  el.focus();
  el.setSelectionRange(start, end);
  el.dispatchEvent(new Event('input', { bubbles: true }));
  return value;
}

export function wrap(el, before, after = '') {
  if (!el) return '';
  const start = el.selectionStart ?? 0;
  const end = el.selectionEnd ?? 0;
  const selected = el.value.slice(start, end);
  const next = el.value.slice(0, start) + before + selected + after + el.value.slice(end);
  return commit(el, next, start + before.length, start + before.length + selected.length);
}

export function prefixLine(el, prefix) {
  if (!el) return '';
  const start = el.selectionStart ?? 0;
  const lineStart = el.value.lastIndexOf('\n', Math.max(0, start - 1)) + 1;
  const next = el.value.slice(0, lineStart) + prefix + el.value.slice(lineStart);
  return commit(el, next, start + prefix.length, start + prefix.length);
}
