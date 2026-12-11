import { useState } from 'react';
import { activateWaitingWorker } from '../../pwa/register';

export function UpdateToast({ onDismiss }: { onDismiss: () => void }) {
  const [activationState, setActivationState] = useState<'idle' | 'pending' | 'failed'>('idle');

  function dismiss() {
    onDismiss();
  }

  async function requestUpdate() {
    setActivationState('pending');
    try {
      const result = await activateWaitingWorker();
      setActivationState(result === 'failed' ? 'failed' : 'idle');
    } catch {
      setActivationState('failed');
    }
  }

  return (
    <div className="pwa-update-banner" role="status" aria-live="polite">
      <span>{activationState === 'failed' ? 'به‌روزرسانی اعمال نشد.' : 'نسخهٔ تازهٔ فروشگاه آماده است.'}</span>
      <div>
        {activationState === 'failed' ? (
          <button type="button" className="pwa-toast-primary" onClick={dismiss}>
            ادامه با نسخهٔ فعلی
          </button>
        ) : (
          <button type="button" className="pwa-toast-primary" disabled={activationState === 'pending'} onClick={() => void requestUpdate()}>
            {activationState === 'pending' ? 'در حال ارسال درخواست…' : 'همین حالا'}
          </button>
        )}
        {activationState !== 'failed' && (
          <button type="button" className="pwa-toast-ghost" onClick={dismiss}>
            بعداً
          </button>
        )}
        <button type="button" className="pwa-prompt-close" aria-label="بستن پیام به‌روزرسانی" onClick={dismiss}>×</button>
      </div>
    </div>
  );
}
