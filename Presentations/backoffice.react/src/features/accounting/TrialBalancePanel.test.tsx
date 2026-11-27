import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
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
});
