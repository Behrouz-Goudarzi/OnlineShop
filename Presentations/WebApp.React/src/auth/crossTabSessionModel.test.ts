import { describe, expect, it, vi } from 'vitest';

interface PendingRefresh {
  attemptId: string;
  sessionId: string;
  revision: number;
}

interface SharedSession {
  sessionId: string;
  revision: number;
  status: 'active' | 'logged-out';
  refreshToken: string | null;
  pending?: PendingRefresh;
}

class SharedStorage {
  private value: SharedSession;
  failNextWrite = false;

  constructor(initial: SharedSession) {
    this.value = { ...initial };
  }

  read(): SharedSession {
    return { ...this.value, pending: this.value.pending && { ...this.value.pending } };
  }

  write(value: SharedSession): void {
    if (this.failNextWrite) {
      this.failNextWrite = false;
      throw new Error('synthetic storage write failure');
    }
    this.value = { ...value, pending: value.pending && { ...value.pending } };
  }
}

class SharedLock {
  available = true;
  private tail: Promise<void> = Promise.resolve();

  async acquire(): Promise<() => void> {
    if (!this.available) throw new Error('synthetic lock unavailable');
    let releaseTurn!: () => void;
    const previous = this.tail;
    this.tail = new Promise<void>(resolve => { releaseTurn = resolve; });
    await previous;
    let released = false;
    return () => {
      if (released) return;
      released = true;
      releaseTurn();
    };
  }
}

interface RefreshResult {
  accessToken: string;
  refreshToken: string;
}

interface FakeTransport {
  refresh: (refreshToken: string, attemptId: string) => Promise<RefreshResult>;
  getMe: (accessToken: string) => Promise<boolean>;
  protectedRequest: (accessToken: string) => Promise<'ok' | 'unauthorized'>;
}

class ModelClient {
  private accessToken: string | null = null;
  private observedRevision: number;
  private closed = false;
  private releaseLockOnClose: (() => void) | null = null;
  authenticated = false;

  constructor(
    private readonly storage: SharedStorage,
    private readonly lock: SharedLock,
    private readonly transport: FakeTransport,
    private readonly expectedSessionId: string,
    initialRevision: number
  ) {
    this.observedRevision = initialRevision;
  }

  close(): void {
    this.closed = true;
    this.releaseLockOnClose?.();
    this.releaseLockOnClose = null;
  }

  seedAccessToken(token: string): void {
    this.accessToken = token;
    this.observedRevision = this.storage.read().revision;
  }

  async obtainAccessToken(): Promise<string | null> {
    if (this.closed) return null;
    let record = this.storage.read();
    if (record.status !== 'active' || record.sessionId !== this.expectedSessionId) return null;

    if (!this.accessToken || this.observedRevision !== record.revision) {
      const result = await this.refresh();
      if (!result) return null;
      record = this.storage.read();
      if (record.status !== 'active' || record.sessionId !== this.expectedSessionId
        || record.revision !== this.observedRevision) return null;
      this.accessToken = result.accessToken;
    }

    const current = this.storage.read();
    if (this.closed || current.status !== 'active' || current.sessionId !== this.expectedSessionId
      || current.revision !== this.observedRevision || !this.accessToken) return null;

    this.authenticated = await this.transport.getMe(this.accessToken);
    return this.authenticated ? this.accessToken : null;
  }

  async requestProtected(): Promise<'ok' | 'unauthorized' | 'session-changed'> {
    const sessionAtStart = this.expectedSessionId;
    const token = await this.obtainAccessToken();
    if (!token) return 'session-changed';
    const first = await this.transport.protectedRequest(token);
    if (first === 'ok') return 'ok';

    const record = this.storage.read();
    if (this.closed || record.status !== 'active' || record.sessionId !== sessionAtStart) {
      return 'session-changed';
    }
    this.accessToken = null;
    this.authenticated = false;
    const renewed = await this.obtainAccessToken();
    if (!renewed) return 'session-changed';
    const afterRefresh = this.storage.read();
    if (this.closed || afterRefresh.status !== 'active' || afterRefresh.sessionId !== sessionAtStart) {
      return 'session-changed';
    }
    return this.transport.protectedRequest(renewed);
  }

  private async refresh(): Promise<RefreshResult | null> {
    let release: (() => void) | undefined;
    try {
      release = await this.lock.acquire();
    } catch {
      return null;
    }
    this.releaseLockOnClose = release;
    try {
      const current = this.storage.read();
      if (this.closed || current.status !== 'active' || current.sessionId !== this.expectedSessionId) return null;
      if (current.pending) return null;

      const attemptId = `attempt-${current.sessionId}-${current.revision}`;
      const pending: PendingRefresh = {
        attemptId,
        sessionId: current.sessionId,
        revision: current.revision
      };
      try {
        this.storage.write({ ...current, pending });
      } catch {
        return null;
      }

      // The first transport interaction is deliberately after the durable pending write.
      const result = await this.transport.refresh(current.refreshToken!, attemptId);
      if (this.closed) return null;

      const beforeCommit = this.storage.read();
      if (beforeCommit.status !== 'active' || beforeCommit.sessionId !== pending.sessionId
        || beforeCommit.revision !== pending.revision
        || beforeCommit.pending?.attemptId !== pending.attemptId) return null;

      this.storage.write({
        sessionId: current.sessionId,
        revision: current.revision + 1,
        status: 'active',
        refreshToken: result.refreshToken
      });
      this.observedRevision = current.revision + 1;
      return result;
    } catch {
      // A failed/unknown transport result intentionally leaves pending in shared storage.
      return null;
    } finally {
      if (this.releaseLockOnClose === release) this.releaseLockOnClose = null;
      release?.();
    }
  }
}

function makeHarness(refresh: FakeTransport['refresh']) {
  const storage = new SharedStorage({
    sessionId: 'session-A', revision: 4, status: 'active', refreshToken: 'refresh-4'
  });
  const lock = new SharedLock();
  const transport: FakeTransport = {
    refresh: vi.fn(refresh),
    getMe: async accessToken => accessToken.startsWith('access-'),
    protectedRequest: async accessToken => accessToken === 'access-5' ? 'ok' : 'unauthorized'
  };
  return {
    storage,
    lock,
    transport,
    clientA: () => new ModelClient(storage, lock, transport, 'session-A', 4),
    clientB: () => new ModelClient(storage, lock, transport, 'session-A', 4)
  };
}

describe('cross-tab refresh contract model (synthetic clients/storage/lock/transport)', () => {
  it('does not send refresh unless the pending attempt was stored first', async () => {
    let sends = 0;
    const harness = makeHarness(async () => {
      sends++;
      return { accessToken: 'access-5', refreshToken: 'refresh-5' };
    });
    const client = harness.clientA();
    harness.storage.failNextWrite = true;

    expect(await client.obtainAccessToken()).toBeNull();
    expect(sends).toBe(0);
    expect(harness.storage.read().revision).toBe(4);
  });

  it('does not fall back to an uncoordinated refresh when the shared lock is unavailable', async () => {
    const refresh = vi.fn(async () => ({ accessToken: 'access-5', refreshToken: 'refresh-5' }));
    const harness = makeHarness(refresh);
    harness.lock.available = false;

    expect(await harness.clientA().obtainAccessToken()).toBeNull();
    expect(refresh).not.toHaveBeenCalled();
    expect(harness.storage.read().pending).toBeUndefined();
  });

  it('does not retry the old token after the refresh owner closes with pending unresolved', async () => {
    let markSent!: () => void;
    const sent = new Promise<void>(resolve => { markSent = resolve; });
    let finishRefresh!: (value: RefreshResult) => void;
    const heldRefresh = new Promise<RefreshResult>(resolve => { finishRefresh = resolve; });
    const refresh = async () => {
      markSent();
      return heldRefresh;
    };
    const harness = makeHarness(refresh);
    const clientA = harness.clientA();
    const clientB = harness.clientB();

    const firstAttempt = clientA.obtainAccessToken();
    await sent;
    expect(harness.storage.read().pending).toMatchObject({
      sessionId: 'session-A', revision: 4, attemptId: 'attempt-session-A-4'
    });
    clientA.close(); // Simulates tab termination: lock is released, durable pending remains.

    expect(await clientB.obtainAccessToken()).toBeNull();
    expect(harness.transport.refresh).toHaveBeenCalledTimes(1);
    expect(harness.transport.refresh).toHaveBeenCalledWith('refresh-4', 'attempt-session-A-4');
    finishRefresh({ accessToken: 'access-late', refreshToken: 'refresh-late' });
    expect(await firstAttempt).toBeNull();
    expect(harness.storage.read()).toMatchObject({ revision: 4, refreshToken: 'refresh-4' });
    expect(harness.storage.read().pending?.attemptId).toBe('attempt-session-A-4');
  });

  it('requires tab two to obtain and validate an access token after observing a newer revision', async () => {
    const calls: string[] = [];
    const harness = makeHarness(async refreshToken => {
      calls.push(refreshToken);
      const revision = Number(refreshToken.slice('refresh-'.length));
      return { accessToken: `access-${revision + 1}`, refreshToken: `refresh-${revision + 1}` };
    });
    const clientA = harness.clientA();
    const clientB = harness.clientB();

    expect(await clientA.obtainAccessToken()).toBe('access-5');
    expect(harness.storage.read()).toMatchObject({ revision: 5, refreshToken: 'refresh-5' });
    expect(clientB.authenticated).toBe(false);

    // Revision is only evidence of rotation. Tab B performs its own serialized refresh and /me check.
    expect(await clientB.obtainAccessToken()).toBe('access-6');
    expect(harness.storage.read()).toMatchObject({ revision: 6, refreshToken: 'refresh-6' });
    expect(calls).toEqual(['refresh-4', 'refresh-5']);
    expect(clientB.authenticated).toBe(true);
  });

  it.each([
    ['logout', { sessionId: 'session-A', revision: 4, status: 'logged-out' as const, refreshToken: null }],
    ['account replacement', { sessionId: 'session-B', revision: 1, status: 'active' as const, refreshToken: 'other-session-token' }]
  ])('does not commit a late refresh or retry after %s changes the session identity', async (_label, replacement) => {
    let markSent!: () => void;
    const sent = new Promise<void>(resolve => { markSent = resolve; });
    let finishRefresh!: (value: RefreshResult) => void;
    const heldRefresh = new Promise<RefreshResult>(resolve => { finishRefresh = resolve; });
    const protectedCalls: string[] = [];
    const harness = makeHarness(async () => {
      markSent();
      return heldRefresh;
    });
    harness.transport.protectedRequest = async accessToken => {
      protectedCalls.push(accessToken);
      return 'unauthorized';
    };
    const oldTab = harness.clientA();
    oldTab.seedAccessToken('access-4');

    const oldRequest = oldTab.requestProtected();
    await sent;
    harness.storage.write(replacement);
    finishRefresh({ accessToken: 'access-stale', refreshToken: 'refresh-stale' });

    expect(await oldRequest).toBe('session-changed');
    expect(protectedCalls).toEqual(['access-4']);
    expect(harness.storage.read().sessionId).toBe(replacement.sessionId);
    expect(harness.storage.read().revision).toBe(replacement.revision);
  });
});
