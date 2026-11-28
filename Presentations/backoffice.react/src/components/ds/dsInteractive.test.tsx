import { describe, expect, it, vi } from 'vitest';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { CommandPalette } from './CommandPalette';
import { ConfirmDialog } from './ConfirmDialog';
import { DataTable, type Column } from './DataTable';
import { DatePicker } from './DatePicker';
import { Dropdown } from './Dropdown';
import { EmptyState } from './EmptyState';
import { SavedViews } from './SavedViews';
import { Stepper } from './Stepper';

const options = [
  { value: 'dry', label: 'خشکبار' },
  { value: 'spice', label: 'ادویه‌جات' },
  { value: 'legume', label: 'حبوبات' }
];

describe('Dropdown', () => {
  it('opens as a listbox and reports the chosen option', async () => {
    const onChange = vi.fn();
    render(<Dropdown label="دسته" options={options} value={null} onChange={onChange} />);

    await userEvent.click(screen.getByRole('button', { name: /دسته/ }));
    const list = screen.getByRole('listbox');
    expect(within(list).getAllByRole('option')).toHaveLength(3);

    await userEvent.click(within(list).getByRole('option', { name: /ادویه‌جات/ }));
    expect(onChange).toHaveBeenCalledWith('spice');
  });

  it('moves with the arrow keys and selects with Enter', async () => {
    const onChange = vi.fn();
    render(<Dropdown label="دسته" options={options} value="dry" onChange={onChange} />);

    const trigger = screen.getByRole('button', { name: /دسته/ });
    await userEvent.click(trigger);
    await userEvent.keyboard('{ArrowDown}{Enter}');

    expect(onChange).toHaveBeenCalledWith('spice');
  });

  it('closes on Escape without changing the value', async () => {
    const onChange = vi.fn();
    render(<Dropdown label="دسته" options={options} value={null} onChange={onChange} />);

    await userEvent.click(screen.getByRole('button', { name: /دسته/ }));
    await userEvent.keyboard('{Escape}');

    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
    expect(onChange).not.toHaveBeenCalled();
  });
});

describe('Stepper', () => {
  it('increases and decreases by the step', async () => {
    const onChange = vi.fn();
    render(<Stepper label="مقدار" value={500} step={100} onChange={onChange} unit="گرم" />);

    await userEvent.click(screen.getByRole('button', { name: 'افزایش مقدار' }));
    expect(onChange).toHaveBeenCalledWith(600);

    await userEvent.click(screen.getByRole('button', { name: 'کاهش مقدار' }));
    expect(onChange).toHaveBeenCalledWith(400);
  });

  it('disables the decrease button at the minimum and shows the unit', () => {
    render(<Stepper label="مقدار" value={1} min={1} onChange={() => {}} unit="عدد" />);
    expect(screen.getByRole('button', { name: 'کاهش مقدار' })).toBeDisabled();
    expect(screen.getByText('عدد')).toBeInTheDocument();
  });
});

describe('DatePicker', () => {
  it('shows the same day in both calendars', () => {
    render(<DatePicker label="از تاریخ" value="2026-11-28" onChange={() => {}} />);
    expect(screen.getByLabelText('از تاریخ')).toHaveValue('2026-11-28');
    expect(screen.getByText(/شمسی/)).toBeInTheDocument();
    expect(screen.getByText(/میلادی/)).toBeInTheDocument();
  });

  it('reports the value picked from the native input', async () => {
    const onChange = vi.fn();
    render(<DatePicker label="تا تاریخ" value="" onChange={onChange} />);
    await userEvent.type(screen.getByLabelText('تا تاریخ'), '2026-12-01');
    expect(onChange).toHaveBeenCalled();
  });
});

describe('ConfirmDialog', () => {
  it('keeps the confirm button locked until the exact word is typed', async () => {
    const onConfirm = vi.fn();
    render(
      <ConfirmDialog open title="حذف کالا" requireText="حذف" onConfirm={onConfirm} onClose={() => {}} />
    );

    const confirm = screen.getByRole('button', { name: 'تأیید' });
    expect(confirm).toBeDisabled();

    await userEvent.type(screen.getByLabelText(/برای تأیید/), 'حذف');
    expect(confirm).toBeEnabled();

    await userEvent.click(confirm);
    expect(onConfirm).toHaveBeenCalled();
  });

  it('closes on Escape', async () => {
    const onClose = vi.fn();
    render(<ConfirmDialog open title="حذف" onConfirm={() => {}} onClose={onClose} />);
    await userEvent.keyboard('{Escape}');
    expect(onClose).toHaveBeenCalled();
  });
});

describe('CommandPalette', () => {
  const commands = [
    { id: 'orders', label: 'سفارش‌ها', group: 'رفتن به', run: vi.fn() },
    { id: 'catalog', label: 'محصولات', group: 'رفتن به', run: vi.fn() },
    { id: 'new-product', label: 'افزودن محصول', group: 'کارها', keywords: ['new'], run: vi.fn() }
  ];

  it('filters the list as the query changes', async () => {
    render(<CommandPalette open commands={commands} onClose={() => {}} />);
    await userEvent.type(screen.getByRole('combobox'), 'محصول');
    expect(screen.getAllByRole('option')).toHaveLength(2);
  });

  it('runs the highlighted command with Enter', async () => {
    const run = vi.fn();
    const onClose = vi.fn();
    render(<CommandPalette open commands={[{ id: 'one', label: 'تنها', run }]} onClose={onClose} />);
    await userEvent.keyboard('{Enter}');
    expect(run).toHaveBeenCalled();
    expect(onClose).toHaveBeenCalled();
  });

  it('shows the empty text when nothing matches', async () => {
    render(<CommandPalette open commands={commands} onClose={() => {}} emptyText="خالی است" />);
    await userEvent.type(screen.getByRole('combobox'), 'zzz');
    expect(screen.getByText('خالی است')).toBeInTheDocument();
  });
});

describe('EmptyState', () => {
  it('shows one title, one explanation and one action', () => {
    render(<EmptyState title="هنوز کالایی نیست" description="شروع کنید" action={<button type="button">افزودن</button>} />);
    expect(screen.getByText('هنوز کالایی نیست')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'افزودن' })).toBeInTheDocument();
  });
});

describe('SavedViews', () => {
  it('saves the typed name', async () => {
    const onSave = vi.fn();
    render(
      <SavedViews
        views={[{ name: 'سفارش‌های باز', value: { status: 'Paid' } }]}
        onApply={() => {}}
        onSave={onSave}
        onRemove={() => {}}
      />
    );

    await userEvent.click(screen.getByRole('button', { name: /ذخیرهٔ نما/ }));
    await userEvent.type(screen.getByLabelText('نام نمای تازه'), 'امروز');
    await userEvent.click(screen.getByRole('button', { name: 'ذخیره' }));

    expect(onSave).toHaveBeenCalledWith('امروز');
  });
});

describe('DataTable', () => {
  interface Row {
    id: string;
    name: string;
    stock: number;
  }

  const rows: Row[] = [
    { id: 'a', name: 'الف', stock: 1 },
    { id: 'b', name: 'ب', stock: 2 }
  ];
  const columns: Column<Row>[] = [
    { key: 'name', header: 'نام', render: (row) => row.name },
    { key: 'stock', header: 'موجودی', render: (row) => String(row.stock), hiddenByDefault: true }
  ];

  it('selects every row and shows the bulk bar', async () => {
    const onSelectionChange = vi.fn();
    render(
      <DataTable
        caption="جدول"
        columns={columns}
        rows={rows}
        rowKey={(row) => row.id}
        selectedKeys={[]}
        onSelectionChange={onSelectionChange}
        bulkActions={<button type="button">حذف گروهی</button>}
      />
    );

    await userEvent.click(screen.getByLabelText('انتخاب همهٔ ردیف‌ها'));
    expect(onSelectionChange).toHaveBeenCalledWith(['a', 'b']);
  });

  it('hides a column by default and reveals it from the chooser', async () => {
    render(<DataTable caption="جدول" columns={columns} rows={rows} rowKey={(row) => row.id} columnChooser />);
    expect(screen.queryByRole('columnheader', { name: 'موجودی' })).not.toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: /ستون‌ها/ }));
    await userEvent.click(screen.getByLabelText('موجودی'));
    expect(screen.getByRole('columnheader', { name: 'موجودی' })).toBeInTheDocument();
  });
});
