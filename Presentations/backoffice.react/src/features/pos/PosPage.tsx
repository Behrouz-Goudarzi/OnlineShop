import { useCallback, useEffect, useState } from 'react';
import { get, post } from '../../api/client';
import { useAuth } from '../../auth/AuthProvider';
import { canUseBackOffice } from '../../auth/permissions';

type Terminal = { id: string; code: string; name: string; isActive: boolean };
type Shift = { id: string; terminalId: string; openingCash: number; closingCash?: number; cashDifference?: number; openedAt: string };
type ScannedProduct = { productId: string; name: string; sku: string | null; barcode: string; salesUnit: string; pricePerUnit: number; minimumQuantity: number; orderIncrement: number };

export function PosPage() {
  const { user } = useAuth();
  const [terminals, setTerminals] = useState<Terminal[]>([]);
  const [terminalId, setTerminalId] = useState('');
  const [shift, setShift] = useState<Shift | null>(null);
  const [cash, setCash] = useState('');
  const [counted, setCounted] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [scan, setScan] = useState('');
  const [product, setProduct] = useState<ScannedProduct | null>(null);

  const load = useCallback(async () => {
    try {
      const rows = await get<Terminal[]>('api/pos/terminals', { auth: true });
      setTerminals(rows);
      if (!terminalId && rows.length) setTerminalId(rows.find((x) => x.isActive)?.id ?? '');
    } catch (cause) { setError(cause instanceof Error ? cause.message : 'دریافت صندوق‌ها ناموفق بود.'); }
  }, [terminalId]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => {
    if (!terminalId) { setShift(null); return; }
    const controller = new AbortController();
    get<Shift | null>(`api/pos/shifts/open?terminalId=${encodeURIComponent(terminalId)}`, { auth: true, signal: controller.signal })
      .then(setShift).catch(() => setShift(null));
    return () => controller.abort();
  }, [terminalId]);

  async function run(action: () => Promise<void>) {
    setBusy(true); setError(''); setNotice('');
    try { await action(); } catch (cause) { setError(cause instanceof Error ? cause.message : 'عملیات انجام نشد.'); }
    finally { setBusy(false); }
  }

  const money = (value: number) => new Intl.NumberFormat('fa-IR').format(value) + ' ریال';
  return <main dir="rtl" style={{ maxWidth: 900, margin: '2rem auto', padding: '1rem' }}>
    <h1>صندوق فروش</h1>
    <p>صندوق فعال را انتخاب کنید و شیفت را با موجودی نقدی اولیه باز کنید.</p>
    {error && <p role="alert">{error}</p>}
    {notice && <p role="status">{notice}</p>}
    <label>صندوق فروش
      <select value={terminalId} onChange={(event) => setTerminalId(event.target.value)} disabled={busy}>
        <option value="">انتخاب صندوق</option>
        {terminals.filter((terminal) => terminal.isActive).map((terminal) => <option key={terminal.id} value={terminal.id}>{terminal.code} — {terminal.name}</option>)}
      </select>
    </label>
    {!terminals.length && <p>هنوز صندوقی تعریف نشده است. از بخش مدیریت یک صندوق بسازید.</p>}
    {shift ? <section aria-live="polite">
      <h2>شیفت باز است</h2><p>موجودی اولیه و مورد انتظار: {money(shift.openingCash)}</p>
      <form onSubmit={(event) => {
        event.preventDefault();
        const code = scan.trim();
        if (!code) return;
        void run(async () => {
          const result = await get<ScannedProduct>(`api/catalog/barcodes/${encodeURIComponent(code)}`, { auth: true });
          setProduct(result); setScan('');
        });
      }}>
        <label>اسکن یا ورود بارکد
          <input autoFocus value={scan} onChange={(event) => setScan(event.target.value)} aria-label="اسکن یا ورود بارکد" />
        </label>
        <button type="submit" disabled={busy || !scan.trim()}>جستجوی کالا</button>
      </form>
      {product && <p role="status">{product.name} — {product.sku ?? 'بدون SKU'} — {money(product.pricePerUnit)} / {product.salesUnit}</p>}
      <label>وجه نقد شمارش‌شده (ریال)<input inputMode="decimal" value={counted} onChange={(event) => setCounted(event.target.value)} /></label>
      <button disabled={busy || !counted} onClick={() => void run(async () => {
        const result = await post<Shift>(`api/pos/shifts/${shift.id}/close`, { countedCash: Number(counted) }, { auth: true });
        setShift(null); setCounted(''); setCash('');
        setNotice(`شیفت بسته شد. اختلاف صندوق: ${money(result.cashDifference ?? 0)}`);
      })}>بستن شیفت</button>
    </section> : <section>
      <h2>بازکردن شیفت</h2>
      <label>موجودی نقدی اولیه (ریال)<input inputMode="decimal" value={cash} onChange={(event) => setCash(event.target.value)} /></label>
      <button disabled={busy || !terminalId || !cash || Number(cash) < 0} onClick={() => void run(async () => {
        const opened = await post<Shift>('api/pos/shifts', { terminalId, openingCash: Number(cash) }, { auth: true });
        setShift(opened); setCounted('');
      })}>بازکردن شیفت</button>
    </section>}
    {canUseBackOffice(user) && <section>
      <h2>تعریف صندوق</h2>
      <label>کد صندوق<input value={code} onChange={(event) => setCode(event.target.value)} maxLength={32} /></label>
      <label>نام صندوق<input value={name} onChange={(event) => setName(event.target.value)} maxLength={120} /></label>
      <button disabled={busy || !code.trim() || !name.trim()} onClick={() => void run(async () => {
        const created = await post<Terminal>('api/pos/terminals', { code, name }, { auth: true });
        setTerminals((current) => [...current, created]); setTerminalId(created.id); setCode(''); setName('');
      })}>ثبت صندوق</button>
    </section>}
  </main>;
}
