import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ArrowDown, ArrowUp, ArrowUpDown, Columns3 } from 'lucide-react';

export interface Column<T> {
  key: string;
  header: string;
  /** Value used for sorting; return a string or number. */
  sortValue?: (row: T) => string | number;
  render: (row: T) => ReactNode;
  align?: 'start' | 'end';
  width?: string;
  /** Hidden until the reader turns it on in the column chooser. */
  hiddenByDefault?: boolean;
}

export interface DataTableProps<T> {
  columns: Column<T>[];
  rows: T[];
  rowKey: (row: T) => string;
  caption: string;
  loading?: boolean;
  empty?: ReactNode;
  initialSort?: { key: string; direction: 'asc' | 'desc' };
  /** Row keys currently selected. Presence enables the checkbox column. */
  selectedKeys?: string[];
  onSelectionChange?: (keys: string[]) => void;
  /** Buttons shown in the bulk bar while at least one row is selected. */
  bulkActions?: ReactNode;
  /** Shows the column chooser button. */
  columnChooser?: boolean;
  /** Free-form controls rendered above the table (search, filters, views). */
  toolbar?: ReactNode;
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
  initialSort,
  selectedKeys,
  onSelectionChange,
  bulkActions,
  columnChooser = false,
  toolbar
}: DataTableProps<T>) {
  const [sort, setSort] = useState<{ key: string; direction: 'asc' | 'desc' } | null>(initialSort ?? null);
  const [hidden, setHidden] = useState<string[]>(() => columns.filter((column) => column.hiddenByDefault).map((column) => column.key));
  const [chooserOpen, setChooserOpen] = useState(false);
  const selectAllRef = useRef<HTMLInputElement>(null);

  const selectable = Boolean(selectedKeys && onSelectionChange);
  const visibleColumns = columns.filter((column) => !hidden.includes(column.key));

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

  const keys = useMemo(() => rows.map(rowKey), [rows, rowKey]);
  const selectedSet = useMemo(() => new Set(selectedKeys ?? []), [selectedKeys]);
  const allSelected = rows.length > 0 && rows.every((row) => selectedSet.has(rowKey(row)));
  const someSelected = rows.some((row) => selectedSet.has(rowKey(row)));

  useEffect(() => {
    if (selectAllRef.current) selectAllRef.current.indeterminate = someSelected && !allSelected;
  }, [someSelected, allSelected]);

  const emit = (next: string[]) => onSelectionChange?.(next);
  const toggleRow = (key: string) =>
    emit(selectedSet.has(key) ? (selectedKeys ?? []).filter((value) => value !== key) : [...(selectedKeys ?? []), key]);
  const toggleAll = () => emit(allSelected ? [] : keys);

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
    <>
      {(toolbar || columnChooser) && (
        <div className="ds-toolbar">
          {toolbar}
          {columnChooser && (
            <div className="ds-toolbar__spacer" style={{ position: 'relative' }}>
              <button
                type="button"
                className="ds-chip"
                aria-haspopup="true"
                aria-expanded={chooserOpen}
                onClick={() => setChooserOpen((current) => !current)}
              >
                <Columns3 size={14} aria-hidden="true" /> ستون‌ها
              </button>
              {chooserOpen && (
                <ul className="ds-dropdown__menu" style={{ insetInlineStart: 'auto', insetInlineEnd: 0, minInlineSize: '14rem' }}>
                  {columns.map((column) => (
                    <li key={column.key}>
                      <label className="ds-dropdown__item" style={{ minBlockSize: '2.25rem' }}>
                        <input
                          type="checkbox"
                          checked={!hidden.includes(column.key)}
                          onChange={() =>
                            setHidden((current) =>
                              current.includes(column.key)
                                ? current.filter((key) => key !== column.key)
                                : [...current, column.key]
                            )
                          }
                        />
                        <span>{column.header}</span>
                      </label>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}
        </div>
      )}

      {selectable && someSelected && (
        <div className="ds-bulkbar" role="status">
          <span className="ds-bulkbar__count">{selectedKeys!.length} مورد انتخاب شده است</span>
          <span className="ds-toolbar__spacer" />
          {bulkActions}
          <button type="button" className="ds-chip" onClick={() => emit([])}>پاک کردن انتخاب</button>
        </div>
      )}

    <div className="ds-table-wrap">
      <table className="ds-table">
        <caption className="visually-hidden">{caption}</caption>
        <thead>
          <tr>
            {selectable && (
              <th scope="col" style={{ width: 'var(--ds-tap)' }}>
                <input
                  ref={selectAllRef}
                  type="checkbox"
                  aria-label="انتخاب همهٔ ردیف‌ها"
                  checked={allSelected}
                  onChange={toggleAll}
                />
              </th>
            )}
            {visibleColumns.map((column) => {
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
              {selectable && (
                <td>
                  <input
                    type="checkbox"
                    aria-label="انتخاب ردیف"
                    checked={selectedSet.has(rowKey(row))}
                    onChange={() => toggleRow(rowKey(row))}
                  />
                </td>
              )}
              {visibleColumns.map((column) => (
                <td key={column.key} style={{ textAlign: column.align === 'end' ? 'end' : 'start' }}>
                  {column.render(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
    </>
  );
}
