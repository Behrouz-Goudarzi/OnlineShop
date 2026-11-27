export const deliveryTypeOptions = [
  { value: 1, label: 'پیک' },
  { value: 2, label: 'پست' },
  { value: 3, label: 'تحویل حضوری' }
] as const;

export function deliveryTypeLabel(value: number): string {
  return deliveryTypeOptions.find((option) => option.value === value)?.label ?? String(value);
}

/** DayOfWeek follows .NET: 0 = Sunday … 6 = Saturday. */
export const dayOfWeekOptions = [
  { value: 6, label: 'شنبه' },
  { value: 0, label: 'یکشنبه' },
  { value: 1, label: 'دوشنبه' },
  { value: 2, label: 'سه‌شنبه' },
  { value: 3, label: 'چهارشنبه' },
  { value: 4, label: 'پنجشنبه' },
  { value: 5, label: 'جمعه' }
] as const;

export function dayOfWeekLabel(value: number | null | undefined): string {
  if (value === null || value === undefined) return 'همهٔ روزها';
  return dayOfWeekOptions.find((option) => option.value === value)?.label ?? String(value);
}

/** TimeSpan arrives as "HH:mm:ss"; the time input works with "HH:mm". */
export function toTimeInput(value: string): string {
  const match = /^(\d{1,2}):(\d{2})/.exec(value ?? '');
  if (!match) return '';
  return `${match[1].padStart(2, '0')}:${match[2]}`;
}

export function fromTimeInput(value: string): string | null {
  const match = /^(\d{2}):(\d{2})$/.exec(value);
  if (!match) return null;
  return `${match[1]}:${match[2]}:00`;
}

export function formatTimeRange(start: string, end: string): string {
  return `${toTimeInput(start)} تا ${toTimeInput(end)}`;
}
