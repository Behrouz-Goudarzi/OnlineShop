import { act, type ReactNode } from 'react';
import { useState } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent } from '@testing-library/react';
import { InstallPrompt } from './InstallPrompt';
import { UpdateToast } from './UpdateToast';
import { PwaLayer } from './PwaLayer';
import { activateWaitingWorker } from '../../pwa/register';
import { INSTALL_DISMISS_KEY, UPDATE_DISMISS_KEY } from './promptPreferences';

const pwaMocks = vi.hoisted(() => ({
  activateWaitingWorker: vi.fn(),
  registerServiceWorker: vi.fn<(onUpdateReady: () => void) => void>()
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
  if (root) act(() => root?.unmount());
  host?.remove();
  root = null;
  host = null;
  window.localStorage.clear();
  vi.useRealTimers();
  vi.clearAllMocks();
  pwaMocks.registerServiceWorker.mockReset();
});

describe('PWA prompts', () => {
  it('lets the shopper close an update prompt and activates immediately on request', () => {
    const onDismiss = vi.fn();
    const container = mount(<UpdateToast onDismiss={onDismiss} />);
    const update = [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('همین حالا'));
    act(() => update?.click());
    expect(activateWaitingWorker).toHaveBeenCalledOnce();

    const close = container.querySelector<HTMLButtonElement>('[aria-label="بستن پیام به‌روزرسانی"]');
    act(() => close?.click());
    expect(onDismiss).toHaveBeenCalledOnce();
    expect(window.localStorage.getItem(UPDATE_DISMISS_KEY)).not.toBeNull();
  });

  it('automatically dismisses update prompts after eight seconds', () => {
    vi.useFakeTimers();
    const onDismiss = vi.fn();
    const container = mount(<UpdateToast onDismiss={onDismiss} />);
    act(() => vi.advanceTimersByTime(8_000));
    expect(onDismiss).toHaveBeenCalledOnce();
    expect(window.localStorage.getItem(UPDATE_DISMISS_KEY)).not.toBeNull();
    expect(container.querySelector('[role="status"]')).not.toBeNull();
  });

  it('preserves an unsent form draft until the user chooses to activate the update', async () => {
    vi.useFakeTimers();
    let announceUpdateReady: (() => void) | undefined;
    pwaMocks.registerServiceWorker.mockImplementation((onUpdateReady) => {
      announceUpdateReady = onUpdateReady;
    });
    const container = mount(<><LocalDraftForm /><PwaLayer /></>);
    const draft = container.querySelector('input');
    if (!draft) throw new Error('Local draft input not found');
    fireEvent.change(draft, { target: { value: 'unsent form draft' } });
    expect(draft.value).toBe('unsent form draft');

    act(() => announceUpdateReady?.());
    await act(async () => { await Promise.resolve(); });

    expect(container.querySelector('.pwa-toast-primary')).not.toBeNull();
    expect(draft.value).toBe('unsent form draft');
    expect(activateWaitingWorker).not.toHaveBeenCalled();

    const applyUpdate = container.querySelector<HTMLButtonElement>('.pwa-toast-primary');
    if (!applyUpdate) throw new Error('Apply update button not found');
    act(() => applyUpdate.click());

    expect(activateWaitingWorker).toHaveBeenCalledOnce();
    expect(draft.value).toBe('unsent form draft');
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
