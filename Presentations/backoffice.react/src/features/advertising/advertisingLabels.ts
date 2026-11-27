export const placementOptions = [
  { value: 1, label: 'صفحهٔ اصلی' },
  { value: 2, label: 'صفحهٔ محصول' },
  { value: 3, label: 'صفحهٔ محتوا' }
] as const;

export function placementLabel(value: number): string {
  return placementOptions.find((option) => option.value === value)?.label ?? String(value);
}

const statusLabels: Record<number, string> = {
  1: 'پیش‌نویس',
  2: 'فعال',
  3: 'متوقف',
  4: 'بایگانی'
};

export function campaignStatusLabel(value: number): string {
  return statusLabels[value] ?? String(value);
}

export function toLocalDateTimeInput(value: string | Date): string {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const offset = date.getTimezoneOffset();
  return new Date(date.getTime() - offset * 60_000).toISOString().slice(0, 16);
}

export function fromLocalDateTimeInput(value: string): string | null {
  if (!value) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
}
