import { useEffect } from 'react';
import { activateWaitingWorker } from '../../pwa/register';
import { PROMPT_AUTO_DISMISS_MS } from './promptPreferences';

export function UpdateToast({ onDismiss }: { onDismiss: () => void }) {
  useEffect(() => {
    const timer = window.setTimeout(() => {
      onDismiss();
    }, PROMPT_AUTO_DISMISS_MS);
    return () => window.clearTimeout(timer);
  }, [onDismiss]);

  function dismiss() {
    onDismiss();
  }

  return (
    <div className="pwa-toast" role="status" aria-live="polite">
      <span>نسخهٔ تازهٔ فروشگاه آماده است.</span>
      <div>
        <button type="button" className="pwa-toast-primary" onClick={() => activateWaitingWorker()}>
          همین حالا
        </button>
        <button type="button" className="pwa-toast-ghost" onClick={dismiss}>
          بعداً
        </button>
        <button type="button" className="pwa-prompt-close" aria-label="بستن پیام به‌روزرسانی" onClick={dismiss}>×</button>
      </div>
    </div>
  );
}
