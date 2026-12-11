import { useEffect, useState } from 'react';
import { Bell } from 'lucide-react';
import { get } from '../../api/client';

export function SupportNotifications({ className }: { className: string }) {
  const [enabled, setEnabled] = useState(false);
  const [notice, setNotice] = useState('');

  useEffect(() => {
    if (!enabled) return;
    const controller = new AbortController();
    let previous: string | null | undefined;
    let pending = false;
    async function check() {
      if (pending || Notification.permission !== 'granted') return;
      pending = true;
      try {
        const { id } = await get<{ id: string | null }>('api/admin/support/latest-customer-message', {
          auth: true, signal: controller.signal
        });
        if (controller.signal.aborted) return;
        if (id && previous !== undefined && id !== previous) {
          const registration = await navigator.serviceWorker.getRegistration();
          if (controller.signal.aborted) return;
          const options = { body: 'پیام تازه‌ای در صندوق پشتیبانی دارید.', tag: 'support-message' };
          if (registration?.active) await registration.showNotification('پشتیبانی آنلاین', options);
          else throw new Error('No active service worker');
        }
        previous = id;
        setNotice('');
      } catch {
        if (!controller.signal.aborted) setNotice('بررسی اعلان‌های پشتیبانی موقتاً ممکن نیست.');
      } finally { pending = false; }
    }
    void check();
    const timer = window.setInterval(() => void check(), 15000);
    return () => { controller.abort(); window.clearInterval(timer); };
  }, [enabled]);

  const label = enabled ? 'خاموش کردن اعلان پشتیبانی' : 'فعال کردن اعلان پشتیبانی';
  return <>
    <button type="button" className={className} title={label} aria-label={label} aria-pressed={enabled} onClick={async () => {
      if (enabled) { setEnabled(false); setNotice(''); return; }
      try {
        if (!('Notification' in window) || !('serviceWorker' in navigator)) {
          setNotice('این مرورگر اعلان پشتیبانی را در این حالت ارائه نمی‌کند.');
          return;
        }
        const permission = await Notification.requestPermission();
        setEnabled(permission === 'granted');
        setNotice(permission === 'granted' ? '' : 'مجوز اعلان در مرورگر داده نشد.');
      } catch { setNotice('فعال کردن اعلان ممکن نشد.'); }
    }}><Bell aria-hidden="true" /></button>
    {notice && <span role="status">{notice}</span>}
  </>;
}
