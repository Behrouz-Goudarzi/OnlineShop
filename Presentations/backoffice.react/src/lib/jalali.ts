/**
 * Jalali formatting helpers. The storefront and the admin both show dates in the
 * Persian calendar while the API speaks ISO-8601 in UTC (D-13: Tehran time, Jalali
 * display). Intl carries the Persian calendar on every modern runtime, so this file
 * needs no date library.
 */

const jalaliFormatter = new Intl.DateTimeFormat('fa-IR-u-ca-persian', {
  year: 'numeric',
  month: 'long',
  day: 'numeric'
});

const gregorianFormatter = new Intl.DateTimeFormat('fa-IR-u-ca-gregory', {
  year: 'numeric',
  month: 'long',
  day: 'numeric'
});

function parse(iso: string): Date | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(iso)) return null;
  const date = new Date(`${iso}T00:00:00`);
  return Number.isNaN(date.getTime()) ? null : date;
}

/** The same day written in the Persian calendar, or an empty string for a bad value. */
export function toJalaliLabel(iso: string): string {
  const date = parse(iso);
  if (!date) return '';
  try {
    return jalaliFormatter.format(date);
  } catch {
    return '';
  }
}

/** The same day written in the Gregorian calendar with Persian digits. */
export function toGregorianLabel(iso: string): string {
  const date = parse(iso);
  if (!date) return '';
  try {
    return gregorianFormatter.format(date);
  } catch {
    return iso;
  }
}

/** Today in local time as `yyyy-MM-dd`, the value an `<input type="date">` expects. */
export function todayIso(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

/** A new ISO day shifted by `days`, used by the quick presets. */
export function addDaysIso(iso: string, days: number): string {
  const date = parse(iso) ?? new Date();
  date.setDate(date.getDate() + days);
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}
