import { act, type ReactNode } from 'react';
import { useState } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent } from '@testing-library/react';
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';
import { PwaLayer } from './PwaLayer';
import { activateWaitingWorker } from '../../pwa/register';
import { INSTALL_DISMISS_KEY, UPDATE_DISMISS_KEY } from './promptPreferences';
import { createBuildRevision } from '../../../scripts/revision-sw.mjs';

const originalServiceWorker = Object.getOwnPropertyDescriptor(navigator, 'serviceWorker');

const pwaMocks = vi.hoisted(() => ({
  activateWaitingWorker: vi.fn(),
  registerServiceWorker: vi.fn<(onUpdateReady: (revision: string | null) => void) => void>()
}));

vi.mock('../../pwa/register', () => pwaMocks);
vi.mock('../../state/ThemeProvider', () => ({ useTheme: () => ({ theme: 'light' }) }));
vi.mock('../../state/CartProvider', () => ({ useCart: () => ({ itemCount: 0, pendingSyncCount: 0, syncNotice: null }) }));

function LocalDraftForm() {
  const [draft, setDraft] = useState('');
  return (
    <form onSubmit={(event) => event.preventDefault()}>
      <label>
        Local draft
        <input value={draft} onChange={(event) => setDraft(event.target.value)} />
      </label>
    </form>
  );
}

async function buildRevisionForFixture(indexHtml: string): Promise<string> {
  const directory = await mkdtemp(join(tmpdir(), 'shop-update-revision-'));
  try {
    const worker = await readFile(resolve(process.cwd(), 'public/sw.js'));
    await Promise.all([
      writeFile(join(directory, 'index.html'), indexHtml),
      writeFile(join(directory, 'manifest.webmanifest'), '{"name":"shop"}'),
      writeFile(join(directory, 'sw.js'), worker)
    ]);
    return await createBuildRevision(directory);
  } finally {
    await rm(directory, { recursive: true, force: true });
  }
}

function unmount() {
  if (root) act(() => root?.unmount());
  host?.remove();
  root = null;
  host = null;
}

let host: HTMLDivElement | null = null;
let root: Root | null = null;

function mount(element: ReactNode) {
  host = document.createElement('div');
  document.body.append(host);
  root = createRoot(host);
  act(() => root?.render(element));
  return host;
}

afterEach(() => {
  unmount();
  window.localStorage.clear();
  window.sessionStorage.clear();
  vi.useRealTimers();
  vi.clearAllMocks();
  pwaMocks.registerServiceWorker.mockReset();
  pwaMocks.activateWaitingWorker.mockReset();
  if (originalServiceWorker) Object.defineProperty(navigator, 'serviceWorker', originalServiceWorker);
  else Reflect.deleteProperty(navigator, 'serviceWorker');
});

describe('PWA prompts', () => {
  it('lets the shopper close an update prompt and activates immediately on request', async () => {
    pwaMocks.activateWaitingWorker.mockResolvedValue('requested');
    const onDismiss = vi.fn();
    const container = mount(<UpdateToast onDismiss={onDismiss} />);
    const update = [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('همین حالا'));
    await act(async () => { update?.click(); await Promise.resolve(); });
    expect(activateWaitingWorker).toHaveBeenCalledOnce();

    const close = container.querySelector<HTMLButtonElement>('[aria-label="بستن پیام به‌روزرسانی"]');
    act(() => close?.click());
    expect(onDismiss).toHaveBeenCalledOnce();
    expect(window.localStorage.getItem(UPDATE_DISMISS_KEY)).toBeNull();
  });

  it('keeps the update action available until the shopper dismisses it', () => {
    vi.useFakeTimers();
    const onDismiss = vi.fn();
    const container = mount(<UpdateToast onDismiss={onDismiss} />);
    act(() => vi.advanceTimersByTime(8_000));
    expect(onDismiss).not.toHaveBeenCalled();
    expect(window.localStorage.getItem(UPDATE_DISMISS_KEY)).toBeNull();
    expect(container.querySelector('[role="status"]')).not.toBeNull();
    expect(container.querySelector('.pwa-toast-primary')).not.toBeNull();
  });

  it('preserves an unsent form draft until the user chooses to activate the update', async () => {
    vi.useFakeTimers();
    let announceUpdateReady: ((revision: string | null) => void) | undefined;
    pwaMocks.registerServiceWorker.mockImplementation((onUpdateReady) => {
      announceUpdateReady = onUpdateReady;
    });
    const container = mount(<><LocalDraftForm /><PwaLayer /></>);
    const draft = container.querySelector('input');
    if (!draft) throw new Error('Local draft input not found');
    fireEvent.change(draft, { target: { value: 'unsent form draft' } });
    expect(draft.value).toBe('unsent form draft');

    act(() => announceUpdateReady?.(null));
    await act(async () => { await Promise.resolve(); });

    expect(container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(container.querySelector('.pwa-update-banner')).not.toBeNull();
    expect(container.querySelector('.pwa-update-toast')).not.toBeNull();
    expect(draft.value).toBe('unsent form draft');
    expect(activateWaitingWorker).not.toHaveBeenCalled();

    const applyUpdate = container.querySelector<HTMLButtonElement>('.pwa-toast-primary');
    if (!applyUpdate) throw new Error('Apply update button not found');
    act(() => applyUpdate.click());

    expect(activateWaitingWorker).toHaveBeenCalledOnce();
    expect(draft.value).toBe('unsent form draft');
  });

  it('continues with the current version when the waiting worker is gone', async () => {
    vi.useFakeTimers();
    const registrationApi = await vi.importActual<typeof import('../../pwa/register')>('../../pwa/register');
    const workerContainer = {
      getRegistration: vi.fn().mockResolvedValue({ waiting: null }),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn()
    };
    Object.defineProperty(navigator, 'serviceWorker', { configurable: true, value: workerContainer });
    let announceUpdateReady: ((revision: string | null) => void) | undefined;
    pwaMocks.registerServiceWorker.mockImplementation((onUpdateReady) => { announceUpdateReady = onUpdateReady; });
    pwaMocks.activateWaitingWorker.mockImplementation(() => registrationApi.activateWaitingWorker());
    const container = mount(<><LocalDraftForm /><PwaLayer /></>);
    const draft = container.querySelector('input');
    if (!draft) throw new Error('Local draft input not found');
    fireEvent.change(draft, { target: { value: 'unsent form draft' } });
    act(() => announceUpdateReady?.(null));
    await act(async () => { await Promise.resolve(); });

    const applyUpdate = container.querySelector<HTMLButtonElement>('.pwa-toast-primary');
    if (!applyUpdate) throw new Error('Apply update button not found');
    await act(async () => { applyUpdate.click(); await Promise.resolve(); });

    expect(activateWaitingWorker).toHaveBeenCalledOnce();
    expect(workerContainer.addEventListener).not.toHaveBeenCalled();
    expect(container.textContent).toContain('به‌روزرسانی اعمال نشد.');
    expect(container.textContent).toContain('ادامه با نسخهٔ فعلی');
    expect(draft.value).toBe('unsent form draft');

    const continueWithCurrentVersion = [...container.querySelectorAll('button')]
      .find((button) => button.textContent?.includes('ادامه با نسخهٔ فعلی'));
    if (!continueWithCurrentVersion) throw new Error('Continue with current version button not found');
    act(() => continueWithCurrentVersion.click());
    expect(container.querySelector('.pwa-toast-primary')).toBeNull();
    expect(draft.value).toBe('unsent form draft');

    draft.focus();
    fireEvent.change(draft, { target: { value: 'unsent form draft continued' } });
    expect(draft.value).toBe('unsent form draft continued');
    expect(document.activeElement).toBe(draft);
    expect(activateWaitingWorker).toHaveBeenCalledOnce();
  });

  it('dismisses only the same worker revision for the current session', async () => {
    vi.useFakeTimers();
    const revisionA = await buildRevisionForFixture('<script src="/assets/app-a.js"></script>');
    const revisionB = await buildRevisionForFixture('<script src="/assets/app-b.js"></script>');
    expect(revisionA).toMatch(/^[a-f0-9]{12}$/);
    expect(revisionB).toMatch(/^[a-f0-9]{12}$/);
    expect(revisionB).not.toBe(revisionA);
    window.localStorage.setItem(UPDATE_DISMISS_KEY, String(Date.now()));

    const openLayer = () => {
      let announce: ((revision: string | null) => void) | undefined;
      pwaMocks.registerServiceWorker.mockImplementation((onUpdateReady) => { announce = onUpdateReady; });
      const container = mount(<PwaLayer />);
      return {
        container,
        announce: (revision: string | null) => act(() => announce?.(revision))
      };
    };

    let layer = openLayer();
    layer.announce(revisionA);
    expect(layer.container.querySelector('.pwa-toast-primary')).not.toBeNull();
    const close = layer.container.querySelector<HTMLButtonElement>('.pwa-prompt-close');
    if (!close) throw new Error('Update prompt close button not found');
    act(() => close.click());
    expect(layer.container.querySelector('.pwa-toast-primary')).toBeNull();
    expect(window.sessionStorage.getItem(`shop:update-dismissed:${revisionA}`)).toBe('1');
    expect(activateWaitingWorker).not.toHaveBeenCalled();

    unmount();
    layer = openLayer();
    layer.announce(revisionA);
    expect(layer.container.querySelector('.pwa-toast-primary')).toBeNull();
    layer.announce(revisionB);
    expect(layer.container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(activateWaitingWorker).not.toHaveBeenCalled();

    unmount();
    window.sessionStorage.clear();
    layer = openLayer();
    layer.announce(revisionA);
    expect(layer.container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(activateWaitingWorker).not.toHaveBeenCalled();

    unmount();
    layer = openLayer();
    layer.announce(null);
    expect(layer.container.querySelector('.pwa-toast-primary')).not.toBeNull();
    const unknownRevisionClose = layer.container.querySelector<HTMLButtonElement>('.pwa-prompt-close');
    if (!unknownRevisionClose) throw new Error('Unknown-revision update close button not found');
    act(() => unknownRevisionClose.click());
    layer.announce(null);
    expect(layer.container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(activateWaitingWorker).not.toHaveBeenCalled();
  });

  it('keeps the focused draft input active when an update toast appears', async () => {
    vi.useFakeTimers();
    let announceUpdateReady: ((revision: string | null) => void) | undefined;
    pwaMocks.registerServiceWorker.mockImplementation((onUpdateReady) => {
      announceUpdateReady = onUpdateReady;
    });
    const container = mount(<><LocalDraftForm /><PwaLayer /></>);
    const draft = container.querySelector('input');
    if (!draft) throw new Error('Local draft input not found');
    fireEvent.change(draft, { target: { value: 'unsent form draft' } });
    draft.focus();
    expect(document.activeElement).toBe(draft);

    act(() => announceUpdateReady?.(null));
    await act(async () => { await Promise.resolve(); });

    expect(container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(document.activeElement).toBe(draft);

    const keydown = new KeyboardEvent('keydown', { key: 'x', bubbles: true });
    draft.dispatchEvent(keydown);
    expect(keydown.defaultPrevented).toBe(false);
    expect(document.activeElement).toBe(draft);
    fireEvent.input(draft, { target: { value: 'unsent form draftx' }, inputType: 'insertText', data: 'x' });
    expect(draft.value).toBe('unsent form draftx');
    expect(document.activeElement).toBe(draft);
  });

  it('stores a dismissed install prompt and provides a close control', () => {
    const container = mount(<InstallPrompt />);
    const installEvent = new Event('beforeinstallprompt', { cancelable: true }) as Event & {
      prompt: () => Promise<void>;
      userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
    };
    installEvent.prompt = vi.fn().mockResolvedValue(undefined);
    installEvent.userChoice = Promise.resolve({ outcome: 'dismissed' });
    act(() => window.dispatchEvent(installEvent));

    const later = [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('بعداً'));
    act(() => later?.click());
    expect(window.localStorage.getItem(INSTALL_DISMISS_KEY)).not.toBeNull();
  });
});
