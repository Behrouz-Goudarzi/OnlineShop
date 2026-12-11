import { useEffect, useRef, useState } from 'react';
import { get, post } from '../api/client';
import { Seo } from '../components/ui/Seo';
import styles from './SupportPage.module.css';

const api = 'api/support';
type Item = { id: string; subject: string; closed: boolean };
type Thread = Item & { hasOlder: boolean; messages: { id: string; staff: boolean; text: string; createdAt: string }[] };

export function SupportPage({ embedded = false }: { embedded?: boolean }) {
  const [items, setItems] = useState<Item[] | null>(null);
  const [id, setId] = useState('');
  const [thread, setThread] = useState<Thread | null>(null);
  const [subject, setSubject] = useState('');
  const [text, setText] = useState('');
  const [page, setPage] = useState(1);
  const [history, setHistory] = useState(1);
  const [revision, refresh] = useState(0);
  const [readError, setReadError] = useState(false);
  const [writeError, setWriteError] = useState(false);
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);
  const active = thread?.id === id ? thread : null;

  useEffect(() => {
    const controller = new AbortController();
    let running = false;
    const read = async () => {
      if (running || controller.signal.aborted) return;
      running = true;
      const options = { auth: true, signal: controller.signal };
      try {
        const list = await get<Item[]>(api + '?page=' + page, options);
        if (!controller.signal.aborted) setItems(list);
        const detail = id ? await get<Thread>(api + '/' + id + '?page=' + history, options) : null;
        if (!controller.signal.aborted) {
          setThread(detail);
          setReadError(false);
        }
      } catch {
        if (!controller.signal.aborted) setReadError(true);
      } finally { running = false; }
    };
    void read();
    const timer = window.setInterval(() => { if (!document.hidden && history === 1) void read(); }, 6000);
    return () => { controller.abort(); window.clearInterval(timer); };
  }, [id, page, history, revision]);

  function open(next: string) {
    if (next === id) return;
    setId(next);
    setThread(null);
    setHistory(1);
    setText('');
    setWriteError(false);
  }

  async function send(changeStatus = false) {
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    setWriteError(false);
    try {
      if (active) await post(api + '/' + active.id + '/messages', { text }, { auth: true });
      else if (!id) {
        const created = await post<{ id: string }>(api + '/', { subject, text }, { auth: true });
        setSubject('');
        setPage(1);
        setId(created.id);
      }
      if (!changeStatus) setText('');
      setHistory(1);
    } catch { setWriteError(true); }
    finally {
      pending.current = false;
      setBusy(false);
      refresh(value => value + 1);
    }
  }

  return <section className={styles.page}>
    {!embedded && <><Seo title="پشتیبانی آنلاین | فروشگاه" noIndex /><h1>پشتیبانی آنلاین</h1></>}
    <button type="button" className="button" disabled={busy} onClick={() => open('')}>گفت‌وگوی جدید</button>
    {readError && <p role="alert">دریافت گفت‌وگو ناموفق بود. <button type="button" className="button" onClick={() => refresh(value => value + 1)}>تلاش مجدد</button></p>}
    {!items && !readError && <p role="status">در حال بارگذاری…</p>}
    {items?.length === 0 && <p>گفت‌وگویی در این صفحه نیست.</p>}
    <ul className={styles.threads}>{items?.map(item => <li key={item.id}>
      <button type="button" className="button button-secondary" aria-pressed={item.id === id} disabled={busy} onClick={() => open(item.id)}>
        {item.subject} — {item.closed ? 'بسته' : 'باز'}
      </button>
    </li>)}</ul>
    {page > 1 && <button type="button" className="button" onClick={() => setPage(page - 1)}>صفحه قبل</button>}
    {items?.length === 30 && <button type="button" className="button" onClick={() => setPage(page + 1)}>صفحه بعد</button>}
    {id && !active && !readError && <p role="status">در حال دریافت پیام‌ها…</p>}
    {active && <section className={styles.thread}>
      <h2>{active.subject}</h2>
      {active.closed && <p>این گفت‌وگو بسته است.</p>}
      {active.hasOlder && <button type="button" className="button" onClick={() => setHistory(history + 1)}>پیام‌های قدیمی‌تر</button>}
      {history > 1 && <button type="button" className="button" onClick={() => setHistory(history - 1)}>پیام‌های تازه‌تر</button>}
      <ol aria-label="پیام‌ها">{active.messages.map(message => <li key={message.id}>
        <strong>{message.staff ? 'پشتیبانی' : 'شما'}</strong> · <time dateTime={message.createdAt}>{new Date(message.createdAt).toLocaleString('fa-IR')}</time>
        <p dir="auto" style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{message.text}</p>
      </li>)}</ol>

    </section>}
    {writeError && <p role="alert">ثبت تغییر انجام نشد. وضعیت گفت‌وگو را بررسی کنید و دوباره تلاش کنید.</p>}
    {(!id || (active && !active.closed)) && <form className={styles.form} onSubmit={event => { event.preventDefault(); void send(); }}>
      {!id && <label className="field">موضوع<input required maxLength={200} value={subject} disabled={busy} onChange={event => setSubject(event.target.value)} /></label>}
      <label className="field">پیام<textarea required rows={4} maxLength={2000} value={text} disabled={busy} onChange={event => setText(event.target.value)} /></label>
      <button className="button" disabled={busy || !text.trim() || (!id && !subject.trim())}>{busy ? 'در حال ثبت…' : 'ارسال پیام'}</button>
    </form>}
  </section>;
}
