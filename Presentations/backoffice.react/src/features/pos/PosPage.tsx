import { useCallback, useEffect, useRef, useState } from 'react';
import { get, post } from '../../api/client';
import { ApiError } from '../../api/errors';
import { useAuth } from '../../auth/AuthProvider';
import { canUseBackOffice, hasRole, Roles } from '../../auth/permissions';
import { enqueuePosSale, listQueuedPosSales, PosSaleRequest, removeQueuedPosSale } from './posSaleQueue';
import styles from './PosPage.module.css';

type Terminal = { id: string; code: string; name: string; isActive: boolean };
type Shift = { id: string; terminalId: string; openingCash: number; expectedCash: number; cashDifference?: number; openedAt: string };
type ScannedProduct = { productId: string; name: string; sku: string | null; barcode: string; salesUnit: string; pricePerUnit: number; minimumQuantity: number; orderIncrement: number };
type BasketLine = { product: ScannedProduct; quantity: number };
type SaleQuote = { total: number; currency: string; lines: Array<{ productId: string; name: string; unitPrice: number; quantity: number; gross: number; discount: number; tax: number; net: number }> };
type RecordedSale = { id: string; receiptNumber: number; total: number; createdAt: string; voidedAt?: string | null; voidReason?: string | null; lines: Array<{ productId: string; name: string; unitPrice: number; quantity: number; lineTotal: number }>; payments: Array<{ method: string; amount: number }> };
type ShiftReport = { kind: 'X' | 'Z'; id: string; openingCash: number; expectedCash: number; closingCash: number | null; cashDifference: number | null; openedAt: string; closedAt: string | null; saleCount: number; salesTotal: number; voidedSaleCount: number; cashRefundTotal: number; latestReceiptNumber: number | null; payments: Array<{ method: string; total: number; count: number }> };
type HeldBasket = { id: string; heldAt: string; lineCount: number; preview: string | null };
type HeldBasketLine = Omit<ScannedProduct, 'productId'> & { productId: string; quantity: number };

function makeIdempotencyKey(): string {
  return globalThis.crypto?.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function requestPosSaleBackgroundSync(): void {
  void navigator.serviceWorker?.ready.then((registration) => {
    const sync = (registration as ServiceWorkerRegistration & { sync?: { register(tag: string): Promise<void> } }).sync;
    return sync?.register('backoffice-pos-sales');
  }).catch(() => undefined);
}

export function PosPage() {
  const { user, getReceiptLookupSession } = useAuth();
  const authSession = getReceiptLookupSession();
  const operatorId = authSession.operatorId ?? user?.id ?? null;
  const [terminals, setTerminals] = useState<Terminal[]>([]);
  const [terminalId, setTerminalId] = useState('');
  const [shift, setShift] = useState<Shift | null>(null);
  const [openingCash, setOpeningCash] = useState('');
  const [countedCash, setCountedCash] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [scan, setScan] = useState('');
  const [product, setProduct] = useState<ScannedProduct | null>(null);
  const [basket, setBasket] = useState<BasketLine[]>([]);
  const [quote, setQuote] = useState<SaleQuote | null>(null);
  const [cardAmount, setCardAmount] = useState('0');
  const [welfareAmount, setWelfareAmount] = useState('0');
  const [cashAmount, setCashAmount] = useState('0');
  const [receipt, setReceipt] = useState<RecordedSale | null>(null);
  const [report, setReport] = useState<ShiftReport | null>(null);
  const [heldBaskets, setHeldBaskets] = useState<HeldBasket[]>([]);
  const [queueCount, setQueueCount] = useState({ operatorId, count: 0 });
  const queuedSales = queueCount.operatorId === operatorId ? queueCount.count : 0;
  const [queueStatus, setQueueStatus] = useState('');
  const scannerRef = useRef<HTMLInputElement>(null);
  const idempotencyKey = useRef<string | null>(null);
  const syncingQueue = useRef(false);
  const activeQueueOperatorId = useRef(operatorId);
  activeQueueOperatorId.current = operatorId;

  const syncQueuedSales = useCallback(async () => {
    if (!navigator.onLine || syncingQueue.current || !operatorId) return;
    syncingQueue.current = true;
    try {
      const allQueued = await listQueuedPosSales();
      if (activeQueueOperatorId.current !== operatorId) return;
      const queued = allQueued
        .filter((sale) => sale.operatorId === operatorId)
        .sort((left, right) => left.createdAt.localeCompare(right.createdAt));
      setQueueCount({ operatorId, count: queued.length });
      const hasUnownedSales = allQueued.length > queued.length;
      if (hasUnownedSales) setQueueStatus('برخی فروش‌های صف برای اپراتور فعلی قابل همگام‌سازی نیستند.');
      for (const sale of queued) {
        if (activeQueueOperatorId.current !== operatorId) {
          setQueueStatus('اپراتور تغییر کرد؛ فروش‌های صف‌شده با هویت قبلی همگام نشدند.');
          return;
        }
        try {
          await post<RecordedSale>('api/pos/sales', sale.request, { auth: true, idempotencyKey: sale.id });
          await removeQueuedPosSale(sale.id);
        } catch (cause) {
          setQueueStatus(cause instanceof ApiError && cause.status === 409
            ? 'یک فروش آفلاین با وضعیت فعلی شیفت تعارض دارد و در صف باقی مانده است.'
            : 'همگام‌سازی فروش‌های آفلاین کامل نشد؛ فروش‌ها در صف باقی ماندند.');
          return;
        }
      }
      const remaining = await listQueuedPosSales();
      if (activeQueueOperatorId.current !== operatorId) return;
      const remainingForOperator = remaining.filter((sale) => sale.operatorId === operatorId);
      setQueueCount({ operatorId, count: remainingForOperator.length });
      setQueueStatus(remaining.length > remainingForOperator.length
        ? 'برخی فروش‌های صف برای اپراتور فعلی قابل همگام‌سازی نیستند.'
        : queued.length ? 'فروش‌های آفلاین همگام‌سازی شدند.' : '');
    } catch {
      if (activeQueueOperatorId.current === operatorId) setQueueStatus('صف فروش آفلاین در دسترس نیست.');
    } finally {
      syncingQueue.current = false;
    }
  }, [operatorId]);

  useEffect(() => {
    void listQueuedPosSales().then((queued) => {
      if (activeQueueOperatorId.current !== operatorId) return;
      const ownQueue = queued.filter((sale) => sale.operatorId === operatorId);
      setQueueCount({ operatorId, count: ownQueue.length });
      if (queued.length > ownQueue.length) setQueueStatus('برخی فروش‌های صف برای اپراتور فعلی قابل همگام‌سازی نیستند.');
    }).catch(() => {
      if (activeQueueOperatorId.current === operatorId) setQueueStatus('صف فروش آفلاین در دسترس نیست.');
    });
    const syncOnOnline = () => { void syncQueuedSales(); };
    const syncMessage = (event: MessageEvent) => {
      if (event.data?.type === 'POS_SALES_SYNC_REQUIRED') void syncQueuedSales();
    };
    window.addEventListener('online', syncOnOnline);
    navigator.serviceWorker?.addEventListener('message', syncMessage);
    void syncQueuedSales();
    return () => {
      window.removeEventListener('online', syncOnOnline);
      navigator.serviceWorker?.removeEventListener('message', syncMessage);
    };
  }, [operatorId, syncQueuedSales]);

  const load = useCallback(async () => {
    try {
      const rows = await get<Terminal[]>('api/pos/terminals', { auth: true });
      setTerminals(rows);
      if (!terminalId && rows.length) setTerminalId(rows.find((item) => item.isActive)?.id ?? '');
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

  useEffect(() => {
    if (!shift) { setHeldBaskets([]); return; }
    const controller = new AbortController();
    get<HeldBasket[]>(`api/pos/shifts/${shift.id}/held-baskets`, { auth: true, signal: controller.signal })
      .then(setHeldBaskets).catch(() => { if (!controller.signal.aborted) setHeldBaskets([]); });
    return () => controller.abort();
  }, [shift]);

  useEffect(() => {
    if (!shift || basket.length === 0) { setQuote(null); return; }
    const controller = new AbortController();
    post<SaleQuote>('api/pos/sales/quote', basket.map((line) => ({ productId: line.product.productId, quantity: line.quantity })),
      { auth: true, signal: controller.signal })
      .then((result) => { setQuote(result); setError(''); })
      .catch((cause) => { if (!controller.signal.aborted) setError(cause instanceof Error ? cause.message : 'قیمت‌گذاری سبد ناموفق بود.'); });
    return () => controller.abort();
  }, [basket, shift]);

  useEffect(() => {
    if (!quote) return;
    const remaining = Math.max(0, quote.total - Number(cardAmount || 0) - Number(welfareAmount || 0));
    setCashAmount(String(remaining));
  }, [quote, cardAmount, welfareAmount]);

  async function run(action: () => Promise<void>) {
    setBusy(true); setError(''); setNotice('');
    try { await action(); } catch (cause) { setError(cause instanceof Error ? cause.message : 'عملیات انجام نشد.'); }
    finally { setBusy(false); }
  }

  function changeBasket(next: BasketLine[]) {
    idempotencyKey.current = null;
    setReceipt(null);
    setBasket(next);
  }

  function addProduct(scanned: ScannedProduct) {
    const existing = basket.find((line) => line.product.productId === scanned.productId);
    changeBasket(existing
      ? basket.map((line) => line.product.productId === scanned.productId
        ? { ...line, quantity: line.quantity + scanned.orderIncrement }
        : line)
      : [...basket, { product: scanned, quantity: scanned.minimumQuantity }]);
    setProduct(null);
    scannerRef.current?.focus();
  }

  const money = (value: number) => new Intl.NumberFormat('fa-IR').format(value) + ' ریال';
  const unitTitle = (unit: string) => ({ Gram: 'گرم', Piece: 'عدد', Package: 'بسته', Bundle: 'پکیج' }[unit] ?? unit);
  const canSubmitSale = Boolean(shift && quote && basket.length &&
    Number(cashAmount || 0) + Number(cardAmount || 0) + Number(welfareAmount || 0) === quote.total);

  return <main dir="rtl" className={styles.page}>
    <header className={styles.header}>
      <div><p className={styles.eyebrow}>فروش حضوری</p><h1>صندوق فروش</h1></div>
      <label className={styles.terminal}>صندوق فروش
        <select value={terminalId} onChange={(event) => setTerminalId(event.target.value)} disabled={busy}>
          <option value="">انتخاب صندوق</option>
          {terminals.filter((terminal) => terminal.isActive).map((terminal) => <option key={terminal.id} value={terminal.id}>{terminal.code} — {terminal.name}</option>)}
        </select>
      </label>
    </header>
    {error && <p className={styles.error} role="alert">{error}</p>}
    {notice && <p className={styles.notice} role="status">{notice}</p>}
    {(queuedSales > 0 || queueStatus) && <p className={styles.notice} role="status" aria-live="polite">
      {queuedSales > 0 ? `${new Intl.NumberFormat('fa-IR').format(queuedSales)} فروش در صف همگام‌سازی است. ` : ''}{queueStatus}
      {queuedSales > 0 && <button className={styles.secondary} onClick={() => void syncQueuedSales()} disabled={!navigator.onLine}>همگام‌سازی</button>}
    </p>}
    {!terminals.length && <p className={styles.empty}>هنوز صندوقی تعریف نشده است. از بخش مدیریت یک صندوق بسازید.</p>}

    {shift ? <>
      <section className={styles.shiftBar} aria-live="polite">
        <div><strong>شیفت باز</strong><span>موجودی آغازین: {money(shift.openingCash)}</span><span>وجه نقد مورد انتظار: {money(shift.expectedCash)}</span></div>
        <div className={styles.closeShift}>
          <button className={styles.secondary} disabled={busy} onClick={() => void run(async () => {
            setReport(await get<ShiftReport>(`api/pos/shifts/${shift.id}/report`, { auth: true }));
          })}>گزارش میان‌شیفت X</button>
          <label>وجه نقد شمارش‌شده<input inputMode="numeric" value={countedCash} onChange={(event) => setCountedCash(event.target.value)} /></label>
          <button className={styles.secondary} disabled={busy || !countedCash || basket.length > 0 || heldBaskets.length > 0 || queuedSales > 0} onClick={() => void run(async () => {
            const result = await post<Shift>(`api/pos/shifts/${shift.id}/close`, { countedCash: Number(countedCash) }, { auth: true });
            setReport(await get<ShiftReport>(`api/pos/shifts/${shift.id}/report`, { auth: true }));
            setShift(null); setCountedCash(''); setNotice(`شیفت بسته شد. اختلاف صندوق: ${money(result.cashDifference ?? 0)}`);
          })}>بستن شیفت</button>
        </div>
      </section>

      <section className={styles.saleGrid}>
        <div className={styles.workArea}>
          <form className={styles.scanner} onSubmit={(event) => {
            event.preventDefault();
            const scannedCode = scan.trim();
            if (!scannedCode) return;
            void run(async () => {
              const result = await get<ScannedProduct>(`api/catalog/barcodes/${encodeURIComponent(scannedCode)}`, { auth: true });
              setProduct(result); setScan(''); scannerRef.current?.focus();
            });
          }}>
            <label htmlFor="pos-barcode">اسکن بارکد کالا</label>
            <div><input ref={scannerRef} id="pos-barcode" autoFocus value={scan} onChange={(event) => setScan(event.target.value)} autoComplete="off" inputMode="none" enterKeyHint="search" />
              <button type="submit" disabled={busy || !scan.trim()}>جستجو</button></div>
          </form>
          {product && <div className={styles.foundProduct} role="status">
            <div><strong>{product.name}</strong><span>{product.sku ?? 'بدون SKU'} · {money(product.pricePerUnit)} / {unitTitle(product.salesUnit)}</span></div>
            <button onClick={() => addProduct(product)}>افزودن به سبد</button>
          </div>}
          <div className={styles.basket}>
            <h2>سبد فروش <span>{new Intl.NumberFormat('fa-IR').format(basket.length)} کالا</span></h2>
            {basket.length === 0 ? <p className={styles.empty}>برای شروع، بارکد کالا را اسکن کنید.</p> : <>
              <div className={styles.lines}>
                {basket.map((line) => <article className={styles.line} key={line.product.productId}>
                  <div><strong>{line.product.name}</strong><small>{money(line.product.pricePerUnit)} / {unitTitle(line.product.salesUnit)}</small></div>
                  <label>مقدار<input type="number" min={line.product.minimumQuantity} step={line.product.orderIncrement} value={line.quantity}
                    onChange={(event) => changeBasket(basket.map((item) => item.product.productId === line.product.productId
                      ? { ...item, quantity: Number(event.target.value) } : item))} /></label>
                  <button className={styles.remove} aria-label={`حذف ${line.product.name}`} onClick={() => changeBasket(basket.filter((item) => item.product.productId !== line.product.productId))}>حذف</button>
                </article>)}
              </div>
              {quote && <div className={styles.total}><span>مبلغ نهایی</span><strong>{money(quote.total)}</strong></div>}
            </>}
          </div>
          {basket.length > 0 && <button className={styles.secondary} disabled={busy} onClick={() => void run(async () => {
            const held = await post<HeldBasket>('api/pos/baskets/hold', {
              shiftId: shift.id,
              lines: basket.map(({ product, quantity }) => ({ productId: product.productId, name: product.name,
                sku: product.sku, barcode: product.barcode, salesUnit: product.salesUnit,
                pricePerUnit: product.pricePerUnit, minimumQuantity: product.minimumQuantity,
                orderIncrement: product.orderIncrement, quantity }))
            }, { auth: true });
            setHeldBaskets((current) => [...current, { ...held, lineCount: basket.length, preview: basket[0]?.product.name ?? null }]);
            changeBasket([]); setNotice('سبد برای ادامه در همین شیفت نگه داشته شد.');
          })}>نگه‌داشتن سبد</button>}
          {heldBaskets.length > 0 && <section className={styles.receipt} aria-label="سبدهای نگه‌داشته‌شده">
            <h2>سبدهای نگه‌داشته‌شده</h2>
            {heldBaskets.map((held) => <div className={styles.receiptLine} key={held.id}>
              <span>{held.preview ?? 'سبد فروش'} · {new Intl.NumberFormat('fa-IR').format(held.lineCount)} کالا</span>
              <button className={styles.secondary} disabled={busy || basket.length > 0} onClick={() => void run(async () => {
                const resumed = await post<{ id: string; lines: HeldBasketLine[] }>(`api/pos/baskets/${held.id}/resume`, {}, { auth: true });
                changeBasket(resumed.lines.map(({ quantity, ...product }) => ({ product, quantity })));
                setHeldBaskets((current) => current.filter((item) => item.id !== held.id)); setReport(null);
              })}>بازیابی سبد</button>
            </div>)}
          </section>}
        </div>

        <aside className={styles.payment}>
          <h2>پرداخت ترکیبی</h2>
          <label>نقدی (ریال)<input inputMode="numeric" value={cashAmount} onChange={(event) => { idempotencyKey.current = null; setCashAmount(event.target.value); }} /></label>
          <label>کارت‌خوان (ریال)<input inputMode="numeric" value={cardAmount} onChange={(event) => { idempotencyKey.current = null; setCardAmount(event.target.value); }} /></label>
          <label>رفاه (ریال)<input inputMode="numeric" value={welfareAmount} onChange={(event) => { idempotencyKey.current = null; setWelfareAmount(event.target.value); }} /></label>
          <button className={styles.complete} disabled={busy || !canSubmitSale} onClick={() => void run(async () => {
            idempotencyKey.current ??= makeIdempotencyKey();
            const payments = [
              { method: 'Cash', amount: Number(cashAmount) },
              { method: 'CardTerminal', amount: Number(cardAmount) },
              { method: 'Welfare', amount: Number(welfareAmount) }
            ].filter((payment) => payment.amount > 0);
            const request: PosSaleRequest = {
              shiftId: shift.id,
              lines: basket.map((line) => ({ productId: line.product.productId, quantity: line.quantity })),
              payments
            };
            if (!navigator.onLine) {
              await enqueuePosSale({ id: idempotencyKey.current, createdAt: new Date().toISOString(),
                operatorId: operatorId ?? '', request });
              requestPosSaleBackgroundSync();
              idempotencyKey.current = null;
              setBasket([]); setQuote(null); setCardAmount('0'); setWelfareAmount('0'); setCashAmount('0');
              const pending = await listQueuedPosSales();
              const ownPending = pending.filter((sale) => sale.operatorId === operatorId);
              setQueueCount({ operatorId, count: ownPending.length });
              setQueueStatus(pending.length > ownPending.length
                ? 'فروش آفلاین ثبت شد؛ برخی فروش‌های صف برای اپراتور فعلی قابل همگام‌سازی نیستند.'
                : 'فروش آفلاین ثبت محلی شد و پس از اتصال همگام‌سازی می‌شود.');
              return;
            }
            let sale: RecordedSale;
            try {
              sale = await post<RecordedSale>('api/pos/sales', request, { auth: true, idempotencyKey: idempotencyKey.current });
            } catch (cause) {
              if (!(cause instanceof ApiError) || cause.status !== 0) throw cause;
              await enqueuePosSale({ id: idempotencyKey.current, createdAt: new Date().toISOString(),
                operatorId: operatorId ?? '', request });
              requestPosSaleBackgroundSync();
              idempotencyKey.current = null;
              setBasket([]); setQuote(null); setCardAmount('0'); setWelfareAmount('0'); setCashAmount('0');
              setQueueCount((current) => ({ operatorId, count: current.operatorId === operatorId ? current.count + 1 : 1 }));
              setQueueStatus('ارتباط قطع شد؛ فروش در صف محلی قرار گرفت و با اتصال دوباره همگام می‌شود.');
              return;
            }
            idempotencyKey.current = null;
            setBasket([]); setQuote(null); setReceipt(sale); setReport(null); setCardAmount('0'); setWelfareAmount('0'); setCashAmount('0');
            setNotice(`فروش با رسید ${new Intl.NumberFormat('fa-IR').format(sale.receiptNumber)} ثبت شد.`);
            idempotencyKey.current = null;
          })}>ثبت فروش</button>
          <p className={styles.hint}>مبلغ هر روش پرداخت باید با جمع سبد برابر شود. جمع پرداخت نقدی در گزارش بستن شیفت منظور می‌شود.</p>
        </aside>
      </section>
      {receipt && <section className={styles.receipt} aria-label="رسید فروش">
        <p className={styles.receiptBrand}>فروشگاه حبوبات</p><h2>رسید فروش حضوری</h2>
        <p>شماره رسید: {new Intl.NumberFormat('fa-IR').format(receipt.receiptNumber)}</p>
        {receipt.voidedAt && <p className={styles.error}>این فروش باطل شده است: {receipt.voidReason}</p>}
        <p>{new Date(receipt.createdAt).toLocaleString('fa-IR')}</p>
        {receipt.lines.map((line, index) => <div key={`${line.productId}-${index}`} className={styles.receiptLine}>
          <span>{line.name} × {new Intl.NumberFormat('fa-IR').format(line.quantity)}</span><strong>{money(line.lineTotal)}</strong>
        </div>)}
        <div className={styles.total}><span>جمع پرداخت</span><strong>{money(receipt.total)}</strong></div>
        <div className={styles.receiptPayments}>{receipt.payments.map((payment, index) => <p key={index}>{payment.method}: {money(payment.amount)}</p>)}</div>
        <button className={styles.secondary} onClick={() => window.print()}>چاپ رسید ۸۰ میلی‌متری</button>
        {!receipt.voidedAt && (hasRole(user, Roles.supervisor) || hasRole(user, Roles.admin)) && <button className={styles.remove} onClick={() => {
          const reason = window.prompt('دلیل ابطال فروش را وارد کنید:')?.trim();
          if (!reason) return;
          void run(async () => {
            const voided = await post<RecordedSale>(`api/pos/sales/${receipt.id}/void`, { reason }, { auth: true });
            setReceipt((current) => current ? { ...current, ...voided } : current);
            setReport(null); setNotice('فروش باطل شد و مبلغ نقدی از وجه مورد انتظار صندوق کسر شد.');
          });
        }}>ابطال و برگشت نقدی</button>}
      </section>}
    </> : <section className={styles.openShift}>
      <h2>بازکردن شیفت</h2>
      <label>موجودی نقدی اولیه (ریال)<input inputMode="numeric" value={openingCash} onChange={(event) => setOpeningCash(event.target.value)} /></label>
      <button disabled={busy || !terminalId || !openingCash || Number(openingCash) < 0} onClick={() => void run(async () => {
        const opened = await post<Shift>('api/pos/shifts', { terminalId, openingCash: Number(openingCash) }, { auth: true });
        setShift(opened); setCountedCash(''); setOpeningCash('');
      })}>بازکردن شیفت</button>
    </section>}

    {report && <section className={styles.receipt} aria-label={report.kind === 'X' ? 'گزارش میان‌شیفت' : 'گزارش پایان شیفت'}>
      <h2>گزارش {report.kind} صندوق</h2>
      <p>تعداد فروش: {new Intl.NumberFormat('fa-IR').format(report.saleCount)}</p>
      <p>جمع فروش: {money(report.salesTotal)}</p>
      <p>فروش باطل‌شده: {new Intl.NumberFormat('fa-IR').format(report.voidedSaleCount)} · برگشت نقدی: {money(report.cashRefundTotal)}</p>
      <p>وجه نقد مورد انتظار: {money(report.expectedCash)}</p>
      {report.closingCash !== null && <p>وجه شمارش‌شده: {money(report.closingCash)}</p>}
      {report.cashDifference !== null && <p>اختلاف صندوق: {money(report.cashDifference)}</p>}
      {report.payments.map((payment) => <p key={payment.method}>{payment.method}: {money(payment.total)} ({new Intl.NumberFormat('fa-IR').format(payment.count)} پرداخت)</p>)}
    </section>}

    {canUseBackOffice(user) && <section className={styles.manageTerminal}>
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
