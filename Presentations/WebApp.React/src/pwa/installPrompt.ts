export interface DeferredInstallPrompt extends Event {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: 'accepted' | 'dismissed' }>;
}

export type InstallAvailability = 'promptable' | 'manual' | 'installed';

let initialized = false;
let deferredPrompt: DeferredInstallPrompt | null = null;
let installed = false;
const listeners = new Set<() => void>();

function notify(): void {
  for (const listener of listeners) listener();
}

function initialize(): void {
  if (initialized || typeof window === 'undefined' || typeof navigator === 'undefined') return;
  initialized = true;
  installed = Boolean(
    window.matchMedia?.('(display-mode: standalone)').matches ||
    (navigator as Navigator & { standalone?: boolean }).standalone
  );

  window.addEventListener('beforeinstallprompt', (event) => {
    event.preventDefault();
    deferredPrompt = event as DeferredInstallPrompt;
    installed = false;
    notify();
  });
  window.addEventListener('appinstalled', () => {
    deferredPrompt = null;
    installed = true;
    notify();
  });
}

export function getInstallAvailability(): InstallAvailability {
  initialize();
  if (installed) return 'installed';
  return deferredPrompt ? 'promptable' : 'manual';
}

export function subscribeInstallAvailability(listener: () => void): () => void {
  initialize();
  listeners.add(listener);
  return () => listeners.delete(listener);
}

export function isIosInstallFlow(): boolean {
  if (typeof navigator === 'undefined') return false;
  return /iphone|ipad|ipod/i.test(navigator.userAgent) ||
    (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
}

export async function requestAppInstall(): Promise<'accepted' | 'dismissed' | 'unavailable'> {
  initialize();
  const promptEvent = deferredPrompt;
  if (!promptEvent) return 'unavailable';
  deferredPrompt = null;
  notify();

  try {
    await promptEvent.prompt();
    const choice = await promptEvent.userChoice;
    if (choice.outcome === 'accepted') installed = true;
    notify();
    return choice.outcome;
  } catch {
    notify();
    return 'unavailable';
  }
}
