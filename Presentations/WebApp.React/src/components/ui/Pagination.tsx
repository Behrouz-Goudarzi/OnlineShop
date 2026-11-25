export function Pagination({ page, pageSize, totalCount, onChange }: {
  page: number;
  pageSize: number;
  totalCount: number;
  onChange: (page: number) => void;
}) {
  const pages = Math.max(1, Math.ceil(totalCount / pageSize));
  if (pages <= 1) return null;
  return (
    <nav className="pagination" aria-label="صفحه‌بندی">
      <button type="button" className="button button-secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        قبلی
      </button>
      <span>
        صفحه {page} از {pages}
      </span>
      <button type="button" className="button button-secondary" disabled={page >= pages} onClick={() => onChange(page + 1)}>
        بعدی
      </button>
    </nav>
  );
}
