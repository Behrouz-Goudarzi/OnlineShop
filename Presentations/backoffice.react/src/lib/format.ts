const faNumber = new Intl.NumberFormat('fa-IR');
const faDate = new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium' });
const faDateTime = new Intl.DateTimeFormat('fa-IR', { dateStyle: 'medium', timeStyle: 'short' });

export function formatNumber(value: number): string {
  return faNumber.format(value);
}

export function formatDate(value: string | Date | null | undefined): string {
  if (!value) return '—';
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? '—' : faDate.format(date);
}

export function formatDateTime(value: string | Date | null | undefined): string {
  if (!value) return '—';
  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? '—' : faDateTime.format(date);
}

/** Display-only money formatting. The API value keeps its original precision. */
export function formatMoney(value: number, currency = 'تومان'): string {
  return `${formatNumber(value)} ${currency}`;
}

/** Mirrors CurrencyDisplay in the API: only IRR and TOM have Persian labels today. */
export function currencyLabel(code: string | null | undefined): string {
  switch ((code ?? '').trim().toUpperCase()) {
    case 'IRR':
      return 'ریال';
    case 'TOM':
      return 'تومان';
    default:
      return (code ?? '').trim();
  }
}

export function formatAmount(value: number, code?: string | null): string {
  const label = currencyLabel(code);
  return label ? `${formatNumber(value)} ${label}` : formatNumber(value);
}

/** Converts Persian/Arabic digits typed by a user into Latin digits. */
export function toLatinDigits(value: string): string {
  return value
    .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)))
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)));
}

export function parseNumericInput(value: string): number | null {
  const normalized = toLatinDigits(value).replace(/[,٬\s]/g, '');
  if (!normalized) return null;
  const parsed = Number(normalized);
  return Number.isFinite(parsed) ? parsed : null;
}
