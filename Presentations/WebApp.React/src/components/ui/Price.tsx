const currencyNames: Record<string, string> = { TOM: 'تومان', IRR: 'ریال', IRT: 'تومان' };

const formatter = new Intl.NumberFormat('fa-IR', { maximumFractionDigits: 2 });

export function formatMoney(amount: number, currency = 'TOM'): string {
  return `${formatter.format(amount)} ${currencyNames[currency] ?? currency}`;
}

export function Price({ amount, original, currency = 'TOM' }: { amount: number; original?: number | null; currency?: string }) {
  const discounted = original !== null && original !== undefined && original > amount;
  return (
    <span className="price">
      <strong>{formatMoney(amount, currency)}</strong>
      {discounted ? <s>{formatMoney(original, currency)}</s> : null}
    </span>
  );
}
