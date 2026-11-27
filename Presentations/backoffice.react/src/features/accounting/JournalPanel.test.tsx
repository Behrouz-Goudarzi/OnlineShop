import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { createJournalEntry } from '../../api/resources/accounting/actions/createJournalEntry';
import { JournalPanel } from './JournalPanel';

vi.mock('../../api/resources/accounting/actions/createJournalEntry', () => ({ createJournalEntry: vi.fn() }));

const createJournalEntryMock = vi.mocked(createJournalEntry);

const accounts = [
  { id: 'acc-1', code: '1101', name: 'صندوق', type: 'Asset', parentId: null },
  { id: 'acc-2', code: '2101', name: 'بستانکاران', type: 'Liability', parentId: null }
];

describe('JournalPanel', () => {
  it('refuses to submit an unbalanced journal entry', async () => {
    const user = userEvent.setup();
    render(
      <ToastProvider>
        <JournalPanel accounts={accounts} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.type(screen.getByLabelText('شرح سند'), 'خرید مواد اولیه');
    await user.type(screen.getByLabelText('بدهکار ردیف 1'), '100');
    await user.type(screen.getByLabelText('بستانکار ردیف 2'), '50');
    await user.click(screen.getByRole('button', { name: 'ثبت سند' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('جمع بدهکار و بستانکار باید برابر');
    expect(createJournalEntryMock).not.toHaveBeenCalled();
  });

  it('submits a balanced entry with the selected accounts', async () => {
    const user = userEvent.setup();
    createJournalEntryMock.mockResolvedValue({ id: 'j-1', status: 'Posted' });
    render(
      <ToastProvider>
        <JournalPanel accounts={accounts} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.type(screen.getByLabelText('شرح سند'), 'خرید مواد اولیه');
    await user.type(screen.getByLabelText('بدهکار ردیف 1'), '100');
    await user.type(screen.getByLabelText('بستانکار ردیف 2'), '100');
    await user.click(screen.getByRole('button', { name: 'ثبت سند' }));

    expect(createJournalEntryMock).toHaveBeenCalledTimes(1);
    expect(createJournalEntryMock.mock.calls[0]?.[0]).toMatchObject({
      description: 'خرید مواد اولیه',
      post: true,
      lines: [
        { accountId: 'acc-1', debit: 100, credit: 0 },
        { accountId: 'acc-2', debit: 0, credit: 100 }
      ]
    });
  });
});
