export const pageKindOptions = [
  { value: 1, label: 'صفحه' },
  { value: 2, label: 'وبلاگ' },
  { value: 3, label: 'خبر' },
  { value: 4, label: 'مجله' }
] as const;

export const placementOptions = [
  { value: 1, label: 'عمومی' },
  { value: 2, label: 'صفحهٔ اصلی' },
  { value: 3, label: 'صفحهٔ محصول' },
  { value: 4, label: 'درباره ما' },
  { value: 5, label: 'تماس با ما' },
  { value: 6, label: 'پرسش‌های متداول' },
  { value: 7, label: 'قوانین' },
  { value: 8, label: 'ارسال و تحویل' }
] as const;

export const publicationStatusLabels: Record<number, string> = {
  1: 'پیش‌نویس',
  2: 'منتشرشده',
  3: 'بایگانی‌شده'
};

export function publicationStatusLabel(status: number): string {
  return publicationStatusLabels[status] ?? String(status);
}

export function optionLabel(options: readonly { value: number; label: string }[], value: number): string {
  return options.find((option) => option.value === value)?.label ?? String(value);
}

/** The domain accepts letters, digits, dash, underscore and slash only. */
export function isValidSlug(value: string): boolean {
  const slug = value.trim();
  return slug.length > 0 && slug.length <= 160 && /^[\p{L}\p{N}\-_/]+$/u.test(slug);
}
