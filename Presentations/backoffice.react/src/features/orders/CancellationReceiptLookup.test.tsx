import { act, fireEvent, render, screen } from '@testing-library/react';
import { useLayoutEffect } from 'react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../api/config';
import { getCancellationReceipt, type CancellationReceiptLookupResult } from '../../api/resources/orders/actions/getCancellationReceipt';
import { CancellationReceiptLookup } from './CancellationReceiptLookup';
import { createCancellationReceiptReference } from './cancellationReceiptReference';

const authState = vi.hoisted(() => ({
  session: {
    status: 'authenticated' as const,
    sessionIdentity: 'session-aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
    operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
    impersonating: false
  }
}));

vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ getReceiptLookupSession: () => authState.session })
}));
vi.mock('../../api/resources/orders/actions/getCancellationReceipt', () => ({ getCancellationReceipt: vi.fn() }));

const orderA = '11111111-1111-4111-8111-111111111111';
const orderB = 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa';
const requestKeyA = '22222222-2222-4222-8222-222222222222';
const requestKeyB = 'cccccccc-cccc-4ccc-8ccc-cccccccccccc';
const operationId = '33333333-3333-4333-8333-333333333333';

function savedReference(orderId = orderA, idempotencyKey = requestKeyA) {
  return createCancellationReceiptReference({
    apiBaseUrl: API_BASE_URL,
    operatorId: authState.session.operatorId!,
    orderId,
    idempotencyKey,
    expectedOperationId: operationId
  })!;
}

function receipt(restockConfirmation: 'confirmed' | 'unconfirmed' = 'confirmed'): CancellationReceiptLookupResult {
  return { kind: 'receipt', operationId, cancellationApplied: true, restockConfirmation };
}

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;
  const promise = new Promise<T>((resolvePromise, rejectPromise) => {
    resolve = resolvePromise;
    reject = rejectPromise;
  });
  return { promise, resolve, reject };
}

function renderLookup(orderId = orderA) {
  return render(<CancellationReceiptLookup orderId={orderId} />);
}

function LayoutCommitProbe({ sessionIdentity, capture }: { sessionIdentity: string; capture: (value: string | null) => void }) {
  useLayoutEffect(() => {
    capture(document.getElementById('cancellation-receipt-reference') instanceof HTMLTextAreaElement
      ? document.getElementById('cancellation-receipt-reference')!.value
      : null);
  }, [capture, sessionIdentity]);
  return <CancellationReceiptLookup orderId={orderA} />;
}

beforeEach(() => {
  authState.session = {
    status: 'authenticated',
    sessionIdentity: 'session-aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
    operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
    impersonating: false
  };
  vi.mocked(getCancellationReceipt).mockReset();
});

afterEach(() => vi.clearAllMocks());

describe('CancellationReceiptLookup', () => {
  it('hides the previous session reference in the first layout commit for a fresh same-operator session', async () => {
    const observedValues: Array<string | null> = [];
    const capture = (value: string | null) => observedValues.push(value);
    const view = render(
      <LayoutCommitProbe sessionIdentity={authState.session.sessionIdentity} capture={capture} />
    );
    const reference = JSON.stringify(savedReference());
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: reference } });

    authState.session = { ...authState.session, sessionIdentity: 'session-cccccccc-cccc-4ccc-8ccc-cccccccccccc' };
    view.rerender(
      <LayoutCommitProbe sessionIdentity={authState.session.sessionIdentity} capture={capture} />
    );

    expect(observedValues.at(-1)).toBe('');
    expect(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' })).toHaveValue('');
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    authState.session = { ...authState.session, sessionIdentity: 'session-aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa' };
    view.rerender(
      <LayoutCommitProbe sessionIdentity={authState.session.sessionIdentity} capture={capture} />
    );
    expect(observedValues.at(-1)).toBe('');
    expect(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' })).toHaveValue('');
  });

  it('rejects a stale-context submit before rerender, then permits one explicit lookup after re-entry', async () => {
    const user = userEvent.setup();
    vi.mocked(getCancellationReceipt).mockResolvedValue({ kind: 'not_found' });
    const view = renderLookup();
    const reference = JSON.stringify(savedReference());
    const input = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    fireEvent.change(input, { target: { value: reference } });

    authState.session = { ...authState.session, sessionIdentity: 'session-cccccccc-cccc-4ccc-8ccc-cccccccccccc' };
    fireEvent.submit(input.closest('form')!);
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    view.rerender(<CancellationReceiptLookup orderId={orderA} />);
    const freshInput = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    expect(freshInput).toHaveValue('');
    fireEvent.change(freshInput, { target: { value: reference } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('رسیدی با این مرجع قابل مشاهده نیست');
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    expect(getCancellationReceipt).toHaveBeenCalledWith(orderA, requestKeyA, operationId, expect.any(AbortSignal));
  });

  it('waits for an explicit request and presents cancellation and warehouse evidence separately', async () => {
    const user = userEvent.setup();
    vi.mocked(getCancellationReceipt).mockResolvedValue(receipt('unconfirmed'));
    renderLookup();

    const referenceInput = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    expect(getCancellationReceipt).not.toHaveBeenCalled();
    fireEvent.change(referenceInput, { target: { value: JSON.stringify(savedReference()) } });
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));

    expect(await screen.findByText('رسید ثبت لغو را تأیید می‌کند.')).toBeInTheDocument();
    expect(screen.getByText('تأیید گردش انبار در این رسید نامشخص است؛ این مورد به معنی انجام‌نشدن گردش نیست.')).toBeInTheDocument();
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    expect(getCancellationReceipt).toHaveBeenCalledWith(orderA, requestKeyA, operationId, expect.any(AbortSignal));
  });

  it('does not query malformed, mismatching, or impersonated references', async () => {
    const user = userEvent.setup();
    const view = renderLookup();
    const input = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('بررسی دستی لازم است');
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    fireEvent.change(input, { target: { value: '{not-json' } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('بررسی دستی لازم است');
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    await user.clear(input);
    fireEvent.change(input, { target: { value: JSON.stringify(savedReference(orderB)) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(getCancellationReceipt).not.toHaveBeenCalled();

    await user.clear(input);
    authState.session = { ...authState.session, impersonating: true };
    view.rerender(<CancellationReceiptLookup orderId={orderA} />);
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('بررسی دستی لازم است');
    expect(getCancellationReceipt).not.toHaveBeenCalled();
    view.unmount();
  });

  it('uses the specified not-found message without treating it as evidence that cancellation did not happen', async () => {
    const user = userEvent.setup();
    vi.mocked(getCancellationReceipt).mockResolvedValue({ kind: 'not_found' });
    renderLookup();
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('رسیدی با این مرجع قابل مشاهده نیست؛ این پاسخ ثابت نمی‌کند لغو انجام نشده است.');
  });

  it.each(['success', 'failure'] as const)('suppresses a late %s after the active order changes', async outcome => {
    const user = userEvent.setup();
    const pendingLookup = deferred<CancellationReceiptLookupResult>();
    vi.mocked(getCancellationReceipt).mockReturnValue(pendingLookup.promise);
    const view = renderLookup();
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);

    view.rerender(<CancellationReceiptLookup orderId={orderB} />);
    await act(async () => {
      if (outcome === 'success') pendingLookup.resolve(receipt());
      else pendingLookup.reject(new TypeError('private network details'));
    });

    expect(screen.queryByText('رسید ثبت لغو را تأیید می‌کند.')).not.toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' })).toHaveValue('');
  });

  it.each(['success', 'failure'] as const)(
    'invalidates the old reference after a late %s and preserves the newly pasted reference', async outcome => {
    const user = userEvent.setup();
    const pendingLookup = deferred<CancellationReceiptLookupResult>();
    vi.mocked(getCancellationReceipt).mockReturnValue(pendingLookup.promise);
    renderLookup();
    const input = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    fireEvent.change(input, { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    await user.clear(input);
    const nextReference = JSON.stringify(savedReference(orderA, requestKeyB));
    fireEvent.change(input, { target: { value: nextReference } });
    await act(async () => {
      if (outcome === 'success') pendingLookup.resolve(receipt());
      else pendingLookup.reject(new TypeError('private network details'));
    });

    expect(input).toHaveValue(nextReference);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.queryByText(/private network details/)).not.toBeInTheDocument();
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    }
  );

  it('clears old displayed results after logout and a fresh same-operator login', async () => {
    const user = userEvent.setup();
    vi.mocked(getCancellationReceipt).mockResolvedValue(receipt());
    const view = renderLookup();
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    expect(await screen.findByText('رسید ثبت لغو را تأیید می‌کند.')).toBeInTheDocument();

    authState.session = { status: 'anonymous', sessionIdentity: null, operatorId: null, impersonating: false };
    view.rerender(<CancellationReceiptLookup orderId={orderA} />);
    expect(screen.queryByText('رسید ثبت لغو را تأیید می‌کند.')).not.toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' })).toHaveValue('');

    authState.session = {
      status: 'authenticated',
      sessionIdentity: 'session-cccccccc-cccc-4ccc-8ccc-cccccccccccc',
      operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
      impersonating: false
    };
    view.rerender(<CancellationReceiptLookup orderId={orderA} />);
    expect(screen.queryByText('رسید ثبت لغو را تأیید می‌کند.')).not.toBeInTheDocument();
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
  });

  it.each(['success', 'failure'] as const)(
    'does not show an in-flight session A %s after logout and a fresh same-operator login', async outcome => {
      const user = userEvent.setup();
      const pendingLookup = deferred<CancellationReceiptLookupResult>();
      vi.mocked(getCancellationReceipt).mockReturnValue(pendingLookup.promise);
      const view = renderLookup();
      fireEvent.change(
        screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }),
        { target: { value: JSON.stringify(savedReference()) } }
      );
      await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
      expect(getCancellationReceipt).toHaveBeenCalledTimes(1);

      authState.session = { status: 'anonymous', sessionIdentity: null, operatorId: null, impersonating: false };
      view.rerender(<CancellationReceiptLookup orderId={orderA} />);
      authState.session = {
        status: 'authenticated',
        sessionIdentity: 'session-cccccccc-cccc-4ccc-8ccc-cccccccccccc',
        operatorId: 'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',
        impersonating: false
      };
      view.rerender(<CancellationReceiptLookup orderId={orderA} />);

      await act(async () => {
        if (outcome === 'success') pendingLookup.resolve(receipt());
        else pendingLookup.reject(new TypeError('private network details'));
      });

      expect(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' })).toHaveValue('');
      expect(screen.queryByText('رسید ثبت لغو را تأیید می‌کند.')).not.toBeInTheDocument();
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
      expect(screen.queryByRole('status')).not.toBeInTheDocument();
      expect(screen.queryByText(/private network details/)).not.toBeInTheDocument();
      expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    }
  );

  it.each(['success', 'failure'] as const)('does not update the component after a late %s finishes after unmount', async outcome => {
    const user = userEvent.setup();
    const pendingLookup = deferred<CancellationReceiptLookupResult>();
    vi.mocked(getCancellationReceipt).mockReturnValue(pendingLookup.promise);
    const view = renderLookup();
    fireEvent.change(screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' }), { target: { value: JSON.stringify(savedReference()) } });
    await user.click(screen.getByRole('button', { name: 'استعلام رسید' }));
    view.unmount();
    await act(async () => {
      if (outcome === 'success') pendingLookup.resolve(receipt());
      else pendingLookup.reject(new TypeError('private network details'));
    });
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
  });

  it('accepts only an explicit single lookup while pending', async () => {
    const pendingLookup = deferred<CancellationReceiptLookupResult>();
    vi.mocked(getCancellationReceipt).mockReturnValue(pendingLookup.promise);
    renderLookup();
    const input = screen.getByRole('textbox', { name: 'مرجع کامل رسید (JSON نسخه‌دار)' });
    fireEvent.change(input, { target: { value: JSON.stringify(savedReference()) } });
    const button = screen.getByRole('button', { name: 'استعلام رسید' });
    fireEvent.click(button);
    fireEvent.click(button);
    expect(getCancellationReceipt).toHaveBeenCalledTimes(1);
    await act(async () => { pendingLookup.resolve(receipt()); });
  });
});
