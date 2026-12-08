import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { ApiError } from '../../api/errors';
import { getTrialBalance } from '../../api/resources/accounting/actions/getTrialBalance';
import { TrialBalancePanel } from './TrialBalancePanel';

vi.mock('../../api/resources/accounting/actions/getTrialBalance', () => ({ getTrialBalance: vi.fn() }));

const getTrialBalanceMock = vi.mocked(getTrialBalance);

describe('TrialBalancePanel', () => {
  it('shows an empty state when no posted entry exists', async () => {
    getTrialBalanceMock.mockResolvedValue([]);

    render(<TrialBalancePanel refreshKey={0} />);

    expect(await screen.findByText('تراز آزمایشی خالی است')).toBeInTheDocument();
  });

  it('hides the previous trial balance after a refreshed request is denied', async () => {
    let rejectRefresh!: (reason: unknown) => void;
    const refresh = new Promise<Awaited<ReturnType<typeof getTrialBalance>>>((_resolve, reject) => {
      rejectRefresh = reject;
    });
    getTrialBalanceMock
      .mockResolvedValueOnce([
        { accountId: 'account-private', code: '9911', name: 'PRIVATE_BALANCE_MARKER', type: 'Asset', debit: 500, credit: 0 }
      ])
      .mockReturnValueOnce(refresh);

    const { rerender } = render(<TrialBalancePanel refreshKey={0} />);
    expect(await screen.findByText('PRIVATE_BALANCE_MARKER')).toBeInTheDocument();

    rerender(<TrialBalancePanel refreshKey={1} />);
    expect(await screen.findByRole('status')).toBeInTheDocument();
    expect(screen.queryByText('PRIVATE_BALANCE_MARKER')).not.toBeInTheDocument();

    rejectRefresh(new ApiError('Unauthorized', 401));
    expect(await screen.findByRole('alert')).toHaveTextContent('Unauthorized');
    expect(screen.queryByText('PRIVATE_BALANCE_MARKER')).not.toBeInTheDocument();
  });
});
