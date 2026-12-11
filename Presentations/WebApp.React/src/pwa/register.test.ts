import { afterEach, describe, expect, it, vi } from 'vitest';
import { activateWaitingWorker, registerServiceWorker } from './register';

const originalServiceWorker = Object.getOwnPropertyDescriptor(navigator, 'serviceWorker');
const originalReadyState = Object.getOwnPropertyDescriptor(document, 'readyState');
const controllerChangeListeners = new Set<EventListener>();
const reload = vi.fn();

function installBrowser(serviceWorker?: ServiceWorkerContainer): void {
  vi.stubGlobal('navigator', serviceWorker ? { serviceWorker } : {});
  vi.stubGlobal('window', { location: { reload } });
}

function createServiceWorkerContainer(waiting?: ServiceWorker | null) {
  controllerChangeListeners.clear();
  const serviceWorker = {
    getRegistration: vi.fn().mockResolvedValue({ waiting }),
    addEventListener: vi.fn((type: string, listener: EventListener) => {
      if (type === 'controllerchange') controllerChangeListeners.add(listener);
    }),
    removeEventListener: vi.fn((type: string, listener: EventListener) => {
      if (type === 'controllerchange') controllerChangeListeners.delete(listener);
    })
  } as unknown as ServiceWorkerContainer;
  return serviceWorker;
}

function dispatchControllerChange(): void {
  const event = new Event('controllerchange');
  for (const listener of [...controllerChangeListeners]) listener(event);
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
  controllerChangeListeners.clear();
  if (originalServiceWorker) Object.defineProperty(navigator, 'serviceWorker', originalServiceWorker);
  else Reflect.deleteProperty(navigator, 'serviceWorker');
  if (originalReadyState) Object.defineProperty(document, 'readyState', originalReadyState);
});

describe('activateWaitingWorker', () => {
  it('registers immediately when the page load event has already fired', async () => {
    vi.stubEnv('DEV', false);
    Object.defineProperty(document, 'readyState', { configurable: true, value: 'complete' });
    const registration = { waiting: null, addEventListener: vi.fn() } as unknown as ServiceWorkerRegistration;
    const serviceWorker = { register: vi.fn().mockResolvedValue(registration) } as unknown as ServiceWorkerContainer;
    vi.stubGlobal('navigator', { serviceWorker });

    registerServiceWorker(vi.fn());
    await Promise.resolve();

    expect(serviceWorker.register).toHaveBeenCalledWith('/sw.js', { scope: '/' });
  });

  it('waits for load when the document is still loading', async () => {
    vi.stubEnv('DEV', false);
    Object.defineProperty(document, 'readyState', { configurable: true, value: 'loading' });
    const registration = { waiting: null, addEventListener: vi.fn() } as unknown as ServiceWorkerRegistration;
    const serviceWorker = { register: vi.fn().mockResolvedValue(registration) } as unknown as ServiceWorkerContainer;
    vi.stubGlobal('navigator', { serviceWorker });

    registerServiceWorker(vi.fn());
    expect(serviceWorker.register).not.toHaveBeenCalled();
    window.dispatchEvent(new Event('load'));
    await Promise.resolve();

    expect(serviceWorker.register).toHaveBeenCalledOnce();
  });

  it('returns failed when the Service Worker API is unavailable', async () => {
    installBrowser();

    await expect(activateWaitingWorker()).resolves.toBe('failed');
  });

  it('returns failed when registration is unavailable or its lookup rejects', async () => {
    const missingRegistration = createServiceWorkerContainer();
    vi.mocked(missingRegistration.getRegistration).mockResolvedValueOnce(undefined);
    installBrowser(missingRegistration);
    await expect(activateWaitingWorker()).resolves.toBe('failed');
    expect(missingRegistration.addEventListener).not.toHaveBeenCalled();

    const rejectedLookup = createServiceWorkerContainer();
    vi.mocked(rejectedLookup.getRegistration).mockRejectedValueOnce(new Error('lookup failed'));
    installBrowser(rejectedLookup);
    await expect(activateWaitingWorker()).resolves.toBe('failed');
    expect(rejectedLookup.addEventListener).not.toHaveBeenCalled();
  });

  it('returns failed when the registration has no waiting worker', async () => {
    const serviceWorker = createServiceWorkerContainer(null);
    installBrowser(serviceWorker);

    await expect(activateWaitingWorker()).resolves.toBe('failed');
    expect(serviceWorker.addEventListener).not.toHaveBeenCalled();
  });

  it('removes its controller listener after postMessage fails', async () => {
    const waiting = { postMessage: vi.fn(() => { throw new Error('worker unavailable'); }) } as unknown as ServiceWorker;
    const serviceWorker = createServiceWorkerContainer(waiting);
    installBrowser(serviceWorker);

    await expect(activateWaitingWorker()).resolves.toBe('failed');
    expect(serviceWorker.removeEventListener).toHaveBeenCalledOnce();
    dispatchControllerChange();
    expect(reload).not.toHaveBeenCalled();
  });

  it('returns requested after sending SKIP_WAITING and reloads on controllerchange', async () => {
    const waiting = { postMessage: vi.fn() } as unknown as ServiceWorker;
    const serviceWorker = createServiceWorkerContainer(waiting);
    installBrowser(serviceWorker);

    await expect(activateWaitingWorker()).resolves.toBe('requested');
    expect(waiting.postMessage).toHaveBeenCalledWith({ type: 'SKIP_WAITING' });
    expect(reload).not.toHaveBeenCalled();

    dispatchControllerChange();
    expect(reload).toHaveBeenCalledOnce();
  });
});
