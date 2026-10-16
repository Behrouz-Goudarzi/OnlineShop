import './field-light.js';
import './press-feedback.js';
let installPrompt;
const watchers = new Map();
const selectWatchers = new Map();
window.addEventListener('beforeinstallprompt', event => {
    event.preventDefault(); installPrompt = event;
    watchers.forEach(w => w.notify());
});
window.addEventListener('appinstalled', () => { installPrompt = null; watchers.forEach(w => w.notify()); });
export function openDialog(dialog) { if (!dialog.open) dialog.showModal(); }
export function closeDialog(dialog) { dialog.close(); }
export function selectShouldOpenUp(trigger) {
    const rect = trigger.getBoundingClientRect();
    const below = window.innerHeight - rect.bottom;
    const above = rect.top;
    return below < 300 && above > below;
}
export function watchSelectOutside(select, reference) {
    const id = crypto.randomUUID();
    const handler = event => {
        if (!select.contains(event.target)) reference.invokeMethodAsync('CloseSelect').catch(() => {});
    };
    document.addEventListener('click', handler, true);
    selectWatchers.set(id, { handler });
    return id;
}
export function unwatchSelectOutside(id) {
    const watcher = selectWatchers.get(id);
    if (!watcher) return;
    document.removeEventListener('click', watcher.handler, true);
    selectWatchers.delete(id);
}
export async function install() {
    if (!installPrompt) return;
    const prompt = installPrompt; installPrompt = null;
    await prompt.prompt(); await prompt.userChoice;
    watchers.forEach(w => w.notify());
}
export async function watchBrowser(reference) {
    const id = crypto.randomUUID();
    let registration;
    let worker;
    let hasUpdate = false;
    let disposed = false;
    const notify = () => { if (!disposed) reference.invokeMethodAsync('BrowserChanged', navigator.onLine, hasUpdate, !!installPrompt).catch(() => {}); };
    const stateChanged = () => { if (worker?.state === 'installed' && navigator.serviceWorker.controller) { hasUpdate = true; notify(); } };
    const found = () => {
        worker?.removeEventListener('statechange', stateChanged);
        worker = registration.installing;
        worker?.addEventListener('statechange', stateChanged);
    };
    window.addEventListener('online', notify); window.addEventListener('offline', notify);
    watchers.set(id, { notify, dispose: () => {
        disposed = true; window.removeEventListener('online', notify); window.removeEventListener('offline', notify);
        registration?.removeEventListener('updatefound', found); worker?.removeEventListener('statechange', stateChanged);
    }});
    if ('serviceWorker' in navigator && window.isSecureContext) {
        registration = await navigator.serviceWorker.getRegistration();
        if (registration && !disposed) {
            hasUpdate = !!registration.waiting;
            registration.addEventListener('updatefound', found);
            if (registration.installing) found();
        }
    }
    notify(); return id;
}
export function unwatchBrowser(id) { watchers.get(id)?.dispose(); watchers.delete(id); }


