import { useMemo, useState, type ReactNode } from 'react';
import { ArrowDown, ArrowUp, ArrowUpDown } from 'lucide-react';

export interface Column<T> {
  key: string;
  header: string;
  /** Value used for sorting; return a string or number. */
  sortValue?: (row: T) => string | number;
  render: (row: T) => ReactNode;
  align?: 'start' | 'end';
  width?: string;
}

export interface DataTableProps<T> {
  columns: Column<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  caption: string;
  loading?: boolean;
  empty?: ReactNode;
  initialSort?: { key: string; direction: 'asc' | 'desc' };
}

/**
 * skill: card-and-layout
 * Sortable, sticky-header table with a skeleton and an empty state. Sorting is local:
 * it never hides rows the API returned.
 */
export function DataTable<T>({
  columns,
  rows,
  rowKey,
  caption,
  loading,
  empty,
  initialSort
}: DataTableProps<T>) {
  const [sort, setSort] = useState<{ key: string; direction: 'asc' | 'desc' } | null>(initialSort ?? null);

  const sorted = useMemo(() => {
    if (!sort) return rows;
    const column = columns.find((item) => item.key === sort.key);
    if (!column?.sortValue) return rows;
    const factor = sort.direction === 'asc' ? 1 : -1;
    return [...rows].sort((a, b) => {
      const left = column.sortValue!(a);
      const right = column.sortValue!(b);
      if (typeof left === 'number' && typeof right === 'number') return (left - right) * factor;
      return String(left).localeCompare(String(right), 'fa') * factor;
    });
  }, [rows, sort, columns]);

  const toggle = (key: string) => {
    setSort((current) =>
      current?.key === key
        ? { key, direction: current.direction === 'asc' ? 'desc' : 'asc' }
        : { key, direction: 'asc' }
    );
  };

  if (loading) {
    return (
      <div className="ds-table-wrap" aria-busy="true" aria-live="polite">
        <div style={{ padding: 'var(--ds-space-5)', display: 'grid', gap: 'var(--ds-space-3)' }}>
          {Array.from({ length: 6 }, (_, index) => (
            <div key={index} className="ds-skeleton" style={{ height: 20 }} />
          ))}
        </div>
      </div>
    );
  }

  if (!rows.length) {
    return <div className="ds-table-wrap">{empty ?? <div className="ds-empty">موردی برای نمایش نیست.</div>}</div>;
  }

  return (
    <div className="ds-table-wrap">
      <table className="ds-table">
        <caption className="visually-hidden">{caption}</caption>
        <thead>
          <tr>
            {columns.map((column) => {
              const active = sort?.key === column.key;
              const Icon = !column.sortValue ? null : active ? (sort!.direction === 'asc' ? ArrowUp : ArrowDown) : ArrowUpDown;
              return (
                <th key={column.key} scope="col" style={{ width: column.width, textAlign: column.align === 'end' ? 'end' : 'start' }}>
                  {column.sortValue ? (
                    <button
                      type="button"
                      className="ds-table__sort"
                      onClick={() => toggle(column.key)}
                      aria-sort={active ? (sort!.direction === 'asc' ? 'ascending' : 'descending') : 'none'}
                    >
                      {column.header}
                      {Icon && <Icon size={14} aria-hidden="true" />}
                    </button>
                  ) : (
                    column.header
                  )}
                </th>
              );
            })}
          </tr>
        </thead>
        <tbody>
          {sorted.map((row) => (
            <tr key={rowKey(row)}>
              {columns.map((column) => (
                <td key={column.key} style={{ textAlign: column.align === 'end' ? 'end' : 'start' }}>
                  {column.render(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
