import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Button } from './Button';
import { TextField } from './Field';
import { Switch } from './Switch';
import { Modal } from './Modal';
import { DataTable, type Column } from './DataTable';

describe('Button', () => {
  it('renders its label and stays a non-submitting button by default', () => {
    render(<Button>ذخیره</Button>);
    const button = screen.getByRole('button', { name: 'ذخیره' });
    expect(button).toHaveAttribute('type', 'button');
    expect(button).toBeEnabled();
  });

  it('blocks interaction and reports busy while loading', () => {
    render(<Button loading>ذخیره</Button>);
    const button = screen.getByRole('button', { name: 'ذخیره' });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute('aria-busy', 'true');
  });

  it('applies the primary variant class', () => {
    render(<Button variant="primary">ثبت</Button>);
    expect(screen.getByRole('button', { name: 'ثبت' })).toHaveClass('ds-btn', 'ds-btn--primary');
  });
});

describe('TextField', () => {
  it('links the label, the hint and the error to the input', () => {
    render(<TextField label="ایمیل" hint="راهنما" error="ایمیل معتبر نیست." />);
    const input = screen.getByLabelText('ایمیل');
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('alert')).toHaveTextContent('ایمیل معتبر نیست.');
    expect(input).toHaveAccessibleDescription('ایمیل معتبر نیست.');
  });

  it('falls back to the hint when there is no error', () => {
    render(<TextField label="نام" hint="نام نمایشی" />);
    expect(screen.getByLabelText('نام')).toHaveAccessibleDescription('نام نمایشی');
  });
});

describe('Switch', () => {
  it('exposes a switch role and reports the new value', async () => {
    const onChange = vi.fn();
    render(<Switch label="فعال" checked={false} onChange={onChange} />);
    const control = screen.getByRole('switch', { name: 'فعال' });
    await userEvent.click(control);
    expect(onChange).toHaveBeenCalledWith(true);
  });
});

describe('Modal', () => {
  it('closes on Escape', async () => {
    const onClose = vi.fn();
    render(
      <Modal open title="عنوان" onClose={onClose}>
        <p>محتوا</p>
      </Modal>
    );
    expect(screen.getByRole('dialog', { name: 'عنوان' })).toBeInTheDocument();
    await userEvent.keyboard('{Escape}');
    expect(onClose).toHaveBeenCalled();
  });

  it('renders nothing when closed', () => {
    render(
      <Modal open={false} title="عنوان" onClose={() => {}}>
        <p>محتوا</p>
      </Modal>
    );
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  });
});

describe('DataTable', () => {
  interface Row {
    id: string;
    name: string;
    price: number;
  }

  const columns: Column<Row>[] = [
    { key: 'name', header: 'نام', sortValue: (row) => row.name, render: (row) => row.name },
    { key: 'price', header: 'قیمت', sortValue: (row) => row.price, render: (row) => String(row.price) }
  ];

  const rows: Row[] = [
    { id: 'a', name: 'الف', price: 10 },
    { id: 'b', name: 'ب', price: 30 },
    { id: 'c', name: 'ج', price: 20 }
  ];

  it('sorts rows by the requested column', () => {
    render(
      <DataTable
        caption="جدول"
        columns={columns}
        rows={rows}
        rowKey={(row) => row.id}
        initialSort={{ key: 'price', direction: 'desc' }}
      />
    );
    const cells = screen.getAllByRole('cell').map((cell) => cell.textContent);
    expect(cells).toEqual(['ب', '30', 'ج', '20', 'الف', '10']);
  });

  it('shows the empty state when there are no rows', () => {
    render(<DataTable caption="جدول" columns={columns} rows={[]} rowKey={(row) => row.id} />);
    expect(screen.getByText('موردی برای نمایش نیست.')).toBeInTheDocument();
  });
});
