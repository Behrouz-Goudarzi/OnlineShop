export function PageSkeleton({ rows = 3 }: { rows?: number }) {
  return (
    <div className="skeleton-stack" aria-busy="true" aria-live="polite">
      <span className="skeleton skeleton-title" />
      {Array.from({ length: rows }, (_, index) => (
        <span key={index} className="skeleton skeleton-line" />
      ))}
    </div>
  );
}
