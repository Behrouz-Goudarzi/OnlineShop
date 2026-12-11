import { useEffect, useState } from 'react';
import { Bell } from 'lucide-react';
import { get, post, put } from '../../api/client';

const path = 'api/admin/support/push';
const auth = { auth: true };

export function SupportNotifications({ className }: { className: string }) {
  const [enabled, setEnabled] = useState(false);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    void navigator.serviceWorker?.getRegistration()
      .then(registration => registration?.pushManager?.getSubscription())
      .then(subscription => setEnabled(Boolean(subscription))).catch(() => undefined);
  }, []);

  async function toggle() {
    if (!('PushManager' in window) || !('Notification' in window) || !navigator.serviceWorker) {
      setNotice('این مرورگر در حالت فعلی از وب‌پوش پشتیبانی نمی‌کند.');
      return;
    }
    setBusy(true);
    setNotice('');
    try {
      if (!enabled && await Notification.requestPermission() !== 'granted') {
        setNotice('مجوز اعلان داده نشد.');
        return;
      }
      const registration = await navigator.serviceWorker.getRegistration();
      if (!registration?.active) throw new Error('No active service worker');
      const current = await registration.pushManager.getSubscription();
      if (enabled && current) {
        await post(path + '/remove', { endpoint: current.endpoint }, auth);
        await current.unsubscribe();
        setEnabled(false);
        return;
      }
      const { publicKey } = await get<{ publicKey: string }>(path + '/key', auth);
      const key = Uint8Array.from(atob(publicKey.replace(/-/g, '+').replace(/_/g, '/')), value => value.charCodeAt(0));
      const subscription = current ?? await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: key });
      try {
        await put(path, { endpoint: subscription.endpoint }, auth);
      } catch (error) {
        if (!current) await subscription.unsubscribe();
        throw error;
      }
      setEnabled(true);
    } catch {
      setNotice('تغییر اشتراک اعلان انجام نشد. دوباره تلاش کنید.');
    } finally { setBusy(false); }
  }

  const label = enabled ? 'خاموش کردن اعلان پشتیبانی' : 'فعال کردن اعلان پشتیبانی';
  return <>
    <button type="button" className={className} title={label} aria-label={label} aria-pressed={enabled}
      disabled={busy} onClick={() => void toggle()}><Bell aria-hidden="true" /></button>
    {notice && <span role="status">{notice}</span>}
  </>;
}
