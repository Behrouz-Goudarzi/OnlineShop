/** Registers the storefront service worker and reports when a new build is waiting. */
export type WorkerRevision = string | null;
export type UpdateReadyHandler = (revision: WorkerRevision) => void;
export type WorkerActivationResult = 'requested' | 'failed';

const revisionPattern = /^[a-f0-9]{12}$/;
const revisionMessageTimeoutMs = 1_000;

/** Reads the build revision from the candidate worker itself; older workers resolve as unknown. */
export function readWorkerRevision(worker: ServiceWorker): Promise<WorkerRevision> {
  if (typeof MessageChannel === 'undefined') return Promise.resolve(null);

  return new Promise((resolve) => {
    const channel = new MessageChannel();
    let settled = false;
    const finish = (revision: WorkerRevision) => {
      if (settled) return;
      settled = true;
      window.clearTimeout(timeout);
      channel.port1.close();
      resolve(revision);
    };
    const timeout = window.setTimeout(() => finish(null), revisionMessageTimeoutMs);
    channel.port1.onmessage = (event: MessageEvent<{ type?: unknown; revision?: unknown }>) => {
      const data = event.data;
      finish(data?.type === 'BUILD_REVISION' && typeof data.revision === 'string' && revisionPattern.test(data.revision)
        ? data.revision
        : null);
    };
    channel.port1.start();

    try {
      worker.postMessage({ type: 'GET_BUILD_REVISION' }, [channel.port2]);
    } catch {
      finish(null);
    }
  });
}

/** Observes both an already-waiting candidate and newly installed candidates. */
export function observeRegistrationUpdates(
  registration: ServiceWorkerRegistration,
  onUpdateReady: UpdateReadyHandler,
  hasController: () => boolean = () => Boolean(navigator.serviceWorker?.controller)
): void {
  const announce = (candidate: ServiceWorker) => {
    void readWorkerRevision(candidate).then(onUpdateReady);
  };

  if (registration.waiting) announce(registration.waiting);

  registration.addEventListener('updatefound', () => {
    const installing = registration.installing;
    if (!installing) return;
    installing.addEventListener('statechange', () => {
      if (installing.state === 'installed' && hasController()) announce(installing);
    });
  });
}

export function registerServiceWorker(onUpdateReady: UpdateReadyHandler): void {
  if (!('serviceWorker' in navigator) || import.meta.env.DEV) return;

  const register = () => {
    navigator.serviceWorker
      .register('/sw.js', { scope: '/' })
      .then((registration) => {
        observeRegistrationUpdates(registration, onUpdateReady);
      })
      .catch(() => {
        // A failed registration must never break the storefront.
      });
  };

  if (document.readyState === 'complete') register();
  else window.addEventListener('load', register, { once: true });
}

/** Requests takeover from the waiting worker and reloads only after it controls the page. */
export async function activateWaitingWorker(): Promise<WorkerActivationResult> {
  const serviceWorker = 'serviceWorker' in navigator ? navigator.serviceWorker : undefined;
  if (!serviceWorker) return 'failed';

  let registration: ServiceWorkerRegistration | undefined;
  try {
    registration = await serviceWorker.getRegistration();
  } catch {
    return 'failed';
  }

  const waiting = registration?.waiting;
  if (!waiting) return 'failed';

  const reloadOnControllerChange = () => window.location.reload();
  try {
    serviceWorker.addEventListener('controllerchange', reloadOnControllerChange, { once: true });
    waiting.postMessage({ type: 'SKIP_WAITING' });
  } catch {
    serviceWorker.removeEventListener('controllerchange', reloadOnControllerChange);
    return 'failed';
  }

  return 'requested';
}
