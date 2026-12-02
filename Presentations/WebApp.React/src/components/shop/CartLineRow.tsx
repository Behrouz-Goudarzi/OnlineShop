// skill: shared-cart-line + stepper-controls
import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import type { CartLine } from '../../api/types';
import { Icon } from '../../icons/Icon';
import { formatQuantity, formatNumber } from '../../lib/quantity';
import { mediaUrl } from '../../lib/site';
import { useCart } from '../../state/CartProvider';
import { Price, formatMoney } from '../ui/Price';
import styles from './CartLineRow.module.css';

export function CartLineRow({ line, compact = false }: { line: CartLine; compact?: boolean }) {
  const { busy, setQuantity, remove, cart } = useCart();
  const [progress, setProgress] = useState(0);
  const [feedback, setFeedback] = useState<string | null>(null);
  const timer = useRef<number | null>(null);
  const policy = line.product.quantityPolicy ?? { byWeight: false, minimumQuantity: 1, step: 1, maximumQuantity: 999 };
  const minimum = Math.max(1, Math.round(policy.minimumQuantity || 1));
  const step = Math.max(1, Math.round(policy.step || 1));
  const stock = typeof line.product.stockQuantity === 'number' ? Math.floor(line.product.stockQuantity) : policy.maximumQuantity;
  const maximum = Math.max(0, Math.min(policy.maximumQuantity || stock, stock));
  const presets = useMemo(() => [...new Set([step * 2, step * 5])].filter((amount) => amount > step && amount < maximum - line.quantity), [step, maximum, line.quantity]);

  useEffect(() => () => { if (timer.current !== null) window.clearTimeout(timer.current); }, []);

  async function change(next: number) {
    if (busy || next < minimum || next > maximum || next === line.quantity) return;
    setFeedback(null);
    setProgress(0);
    let frame = 0;
    const started = performance.now();
    const tick = (now: number) => {
      setProgress(Math.min(92, ((now - started) / 420) * 92));
      frame = window.requestAnimationFrame(tick);
    };
    frame = window.requestAnimationFrame(tick);
    const ok = await setQuantity(line.id, next);
    window.cancelAnimationFrame(frame);
    setProgress(ok ? 100 : 0);
    setFeedback(ok ? `مقدار به ${formatQuantity(next, policy, line.product.unit)} تغییر کرد.` : 'تغییر مقدار انجام نشد؛ دوباره تلاش کنید.');
    if (timer.current !== null) window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => { setFeedback(null); setProgress(0); }, 2400);
  }

  async function deleteLine() {
    if (busy) return;
    const ok = await remove(line.id);
    if (!ok) {
      setFeedback('حذف کالا انجام نشد؛ دوباره تلاش کنید.');
      if (timer.current !== null) window.clearTimeout(timer.current);
      timer.current = window.setTimeout(() => setFeedback(null), 2400);
    }
  }

  return <li className={`${styles.row} ${compact ? styles.compact : ''}`}>
    {line.product.imageUrl ? <img className={styles.image} src={mediaUrl(line.product.imageUrl)} alt={line.product.name} loading="lazy" decoding="async" width={compact ? 56 : 80} height={compact ? 56 : 80} /> : <span className={styles.imageFallback} aria-hidden="true"><Icon name="Wheat" size={20} /></span>}
    <div className={styles.body}>
      <Link className={styles.name} to={`/products/${encodeURIComponent(line.product.id)}`}>{line.product.name}</Link>
      <small className={styles.meta}>{formatQuantity(line.quantity, policy, line.product.unit)}{policy.byWeight && line.product.price ? ` · هر کیلوگرم ${formatNumber(line.product.price)} ${cart.currency === 'TOM' ? 'تومان' : cart.currency}` : ''}</small>
      <Price amount={line.lineTotal} currency={cart.currency} />
      {line.discount > 0 && !compact ? <small className={styles.meta}>تخفیف {formatMoney(line.discount, cart.currency)}</small> : null}
      {!compact && presets.length ? <div className={styles.presets} aria-label="افزایش سریع مقدار">{presets.map((amount) => <button key={amount} type="button" disabled={busy || line.quantity + amount > maximum} onClick={() => void change(line.quantity + amount)}>+{formatQuantity(amount, policy, line.product.unit)}</button>)}</div> : null}
      {feedback ? <span className={styles.feedback} role="status" aria-live="polite">{feedback}</span> : null}
      {feedback && progress > 0 ? <span className={styles.progress} role="progressbar" aria-label="ثبت مقدار جدید" aria-valuenow={Math.round(progress)}><span style={{ width: `${progress}%` }} /></span> : null}
    </div>
    <div className={styles.controls}>
      <div className={styles.stepper} role="group" aria-label={`مقدار ${line.product.name}`}>
        <button type="button" aria-label={`کاهش ${line.product.name}`} disabled={busy || line.quantity <= minimum} onClick={() => void change(Math.max(minimum, line.quantity - step))}>−</button>
        <output aria-live="polite">{formatQuantity(line.quantity, policy, line.product.unit)}</output>
        <button type="button" aria-label={`افزایش ${line.product.name}`} disabled={busy || line.quantity + step > maximum} onClick={() => void change(line.quantity + step)}>+</button>
      </div>
      <button type="button" className={styles.delete} aria-label={`حذف ${line.product.name} از سبد`} disabled={busy} onClick={() => void deleteLine()}><Icon name="Remove" size={20} /><span>حذف</span></button>
    </div>
  </li>;
}
