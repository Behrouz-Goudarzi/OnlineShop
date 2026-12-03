import { useRef, useState, type FormEvent } from 'react';
import { subscribeBackInStock } from '../../api/resources/catalog/actions/subscribeBackInStock';
import { Button } from '../ui/Button';

interface BackInStockFormProps {
  productId: string;
}

/**
 * skill: input-fields — "tell me when it is back". Shown only while the product is unavailable, so
 * the promise is real. Subscribing twice returns the same waiting row on the server.
 */
export function BackInStockForm({ productId }: BackInStockFormProps) {
  const [email, setEmail] = useState('');
  const [status, setStatus] = useState<'idle' | 'busy' | 'done'>('idle');
  const [error, setError] = useState<string | null>(null);
  const submitting = useRef(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (submitting.current) return;
    const value = email.trim();
    if (!value.includes('@')) {
      setError('ایمیل معتبر وارد کنید تا هنگام موجود شدن خبر دهیم.');
      return;
    }

    submitting.current = true;
    setStatus('busy');
    setError(null);
    try {
      await subscribeBackInStock(productId, value);
      setStatus('done');
    } catch (cause) {
      setStatus('idle');
      setError(cause instanceof Error && cause.message ? cause.message : 'ثبت درخواست انجام نشد.');
    } finally {
      submitting.current = false;
    }
  };

  if (status === 'done') {
    return <p className="inline-note" role="status">ثبت شد. به‌محض موجود شدن این کالا به شما ایمیل می‌زنیم.</p>;
  }

  return (
    <form className="back-in-stock" onSubmit={submit} noValidate>
      <label htmlFor="back-in-stock-email">این کالا ناموجود است؛ هنگام موجود شدن خبرم کنید</label>
      <div className="back-in-stock-row">
        <input
          id="back-in-stock-email"
          type="email"
          inputMode="email"
          autoComplete="email"
          value={email}
          onChange={(event) => setEmail(event.target.value)}
          placeholder="ایمیل شما"
          disabled={status === 'busy'}
        />
        <Button type="submit" variant="secondary" loading={status === 'busy'}>
          خبرم کن
        </Button>
      </div>
      {error ? <p className="inline-error" role="alert">{error}</p> : null}
    </form>
  );
}
