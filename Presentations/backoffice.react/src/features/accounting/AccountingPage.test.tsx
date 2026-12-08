import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ApiError } from '../../api/errors';
import { listAccounts } from '../../api/resources/accounting/actions/listAccounts';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { AccountingPage } from './AccountingPage';

vi.mock('../../api/resources/accounting/actions/listAccounts', () => ({ listAccounts: vi.fn() }));

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

describe('AccountingPage access failures', () => {
  it('hides previously loaded account data while refresh is pending and after a 403', async () => {
    const user = userEvent.setup();
    const response = deferred<Awaited<ReturnType<typeof listAccounts>>>();
    vi.mocked(listAccounts)
      .mockResolvedValueOnce([
        { id: 'account-private', code: '9911', name: 'PRIVATE_ACCOUNT_MARKER', type: 'Asset' }
      ])
      .mockReturnValueOnce(response.promise);

    render(<ToastProvider><AccountingPage /></ToastProvider>);

    expect(await screen.findByText('PRIVATE_ACCOUNT_MARKER')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'به‌روزرسانی' }));
    expect(await screen.findByRole('status')).toBeInTheDocument();
    expect(screen.queryByText('PRIVATE_ACCOUNT_MARKER')).not.toBeInTheDocument();

    response.reject(new ApiError('Forbidden', 403));
    expect(await screen.findByRole('alert')).toHaveTextContent('Forbidden');
    expect(screen.queryByText('PRIVATE_ACCOUNT_MARKER')).not.toBeInTheDocument();
  });
});
