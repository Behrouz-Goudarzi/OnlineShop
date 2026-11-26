import { activateWaitingWorker } from '../../pwa/register';

export function UpdateToast({ onDismiss }: { onDismiss: () => void }) {
  return (
    <div className="pwa-toast" role="status" aria-live="polite">
      <span>نسخهٔ تازهٔ فروشگاه آماده است.</span>
      <div>
        <button type="button" className="pwa-toast-primary" onClick={() => activateWaitingWorker()}>
          به‌روزرسانی
        </button>
        <button type="button" className="pwa-toast-ghost" onClick={onDismiss}>
          بعداً
        </button>
      </div>
    </div>
  );
}
