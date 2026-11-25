export function Spinner({ label = 'در حال بارگذاری…' }: { label?: string }) {
  return (
    <span className="spinner" role="status" aria-live="polite">
      <span className="spinner-dot" />
      <span className="visually-hidden">{label}</span>
    </span>
  );
}
