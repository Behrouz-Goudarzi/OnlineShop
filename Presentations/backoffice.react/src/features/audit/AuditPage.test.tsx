import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ApiError } from '../../api/errors';
import { listAuditEntries } from '../../api/resources/audit/actions/listAuditEntries';
import { AuditPage } from './AuditPage';

vi.mock('../../api/resources/audit/actions/listAuditEntries', () => ({ listAuditEntries: vi.fn() }));

describe('AuditPage errors', () => {
  it('replaces old audit rows with a safe error without exposing server details', async () => {
    const user = userEvent.setup();
    const fixtureMarker = 'OS128_FIXTURE_MARKER';
    const tokenMarker = 'OS128_BEARER_TOKEN_MARKER';
    const stackMarker = 'OS128_STACK_TRACE_MARKER';
    const error = new ApiError(`${fixtureMarker} ${tokenMarker}`, 500, {
      detail: `${fixtureMarker} ${tokenMarker}`,
      trace: stackMarker
    });
    error.stack = `Error: ${error.message}\n${stackMarker}`;
    vi.mocked(listAuditEntries)
      .mockResolvedValueOnce({
        items: [{
          id: 'audit-1', occurredAt: '2026-12-09T12:00:00Z', actorId: 'operator-1',
          actorName: 'OLD_AUDIT_ROW_MARKER', action: 'OrderUpdated', entityType: 'orders',
          entityId: 'order-1', before: null, after: null, ipAddress: '127.0.0.1', statusCode: 200
        }],
        totalCount: 1,
        page: 1,
        pageSize: 50
      })
      .mockRejectedValueOnce(error);

    render(<AuditPage />);
    expect(await screen.findByText('OLD_AUDIT_ROW_MARKER')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'تازه‌سازی' }));
    const alert = await screen.findByRole('alert');

    expect(alert).toHaveTextContent('بارگذاری ردپای حسابرسی انجام نشد.');
    expect(alert).not.toHaveTextContent(fixtureMarker);
    expect(alert).not.toHaveTextContent(tokenMarker);
    expect(alert).not.toHaveTextContent(stackMarker);
    expect(screen.queryByText('OLD_AUDIT_ROW_MARKER')).not.toBeInTheDocument();
    expect(document.body).not.toHaveTextContent(fixtureMarker);
    expect(document.body).not.toHaveTextContent(tokenMarker);
    expect(document.body).not.toHaveTextContent(stackMarker);
  });
});
