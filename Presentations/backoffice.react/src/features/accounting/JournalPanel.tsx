import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle, Plus, Trash2 } from 'lucide-react';
import { createJournalEntry } from '../../api/resources/accounting/actions/createJournalEntry';
import type { AccountItem } from '../../api/resources/accounting/types';
import { useToast } from '../../components/ui/ToastProvider';
import { formatNumber, parseNumericInput } from '../../lib/format';
import styles from './AccountingPage.module.css';

interface DraftLine {
  key: string;
  accountId: string;
  debit: string;
  credit: string;
  description: string;
}

let lineSequence = 0;

function newLine(accountId = ''): DraftLine {
  lineSequence += 1;
  return { key: `line-${lineSequence}`, accountId, debit: '', credit: '', description: '' };
}

function todayIsoDate(): string {
  const now = new Date();
  const pad = (value: number) => String(value).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

function amountOf(value: string): number {
  return parseNumericInput(value) ?? 0;
}

export function JournalPanel({ accounts, onChanged }: { accounts: AccountItem[]; onChanged: () => void }) {
  const { notify } = useToast();
  const [date, setDate] = useState(todayIsoDate);
  const [description, setDescription] = useState('');
  const [lines, setLines] = useState<DraftLine[]>(() => [newLine(accounts[0]?.id), newLine(accounts[1]?.id ?? accounts[0]?.id)]);
  const [post, setPost] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const busyRef = useRef(false);

  const totalDebit = lines.reduce((sum, line) => sum + amountOf(line.debit), 0);
  const totalCredit = lines.reduce((sum, line) => sum + amountOf(line.credit), 0);
  const balanced = totalDebit > 0 && Math.round(totalDebit * 100) === Math.round(totalCredit * 100);

  const update = (key: string, patch: Partial<DraftLine>) => {
    setLines((current) => current.map((line) => line.key === key ? { ...line, ...patch } : line));
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setError(null);

    if (!date) { setError('تاریخ سند الزامی است.'); return; }
    if (!description.trim()) { setError('شرح سند الزامی است.'); return; }
    if (lines.length < 2) { setError('هر سند باید دست‌کم دو ردیف داشته باشد.'); return; }
    for (const [index, line] of lines.entries()) {
      if (!line.accountId) { setError(`حساب ردیف ${index + 1} انتخاب نشده است.`); return; }
      const debit = amountOf(line.debit);
      const credit = amountOf(line.credit);
      if (debit < 0 || credit < 0) { setError(`مبلغ منفی در ردیف ${index + 1} مجاز نیست.`); return; }
      if ((debit > 0 && credit > 0) || (debit === 0 && credit === 0)) {
        setError(`ردیف ${index + 1} باید فقط بدهکار یا فقط بستانکار داشته باشد.`);
        return;
      }
    }
    if (!balanced) {
      setError('جمع بدهکار و بستانکار باید برابر و بزرگ‌تر از صفر باشد.');
      return;
    }

    busyRef.current = true;
    setBusy(true);
    try {
      const result = await createJournalEntry({
        date,
        description: description.trim(),
        post,
        lines: lines.map((line) => ({
          accountId: line.accountId,
          debit: amountOf(line.debit),
          credit: amountOf(line.credit),
          description: line.description.trim() || null
        }))
      });
      notify(`سند «${description.trim()}» با وضعیت ${result.status === 'Posted' ? 'ثبت‌شده' : 'پیش‌نویس'} ذخیره شد.`, 'success');
      setDescription('');
      setLines([newLine(accounts[0]?.id), newLine(accounts[1]?.id ?? accounts[0]?.id)]);
      onChanged();
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'ثبت سند انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  return (
    <form className={styles.card} onSubmit={submit} aria-label="ثبت سند حسابداری" noValidate>
      <h2 className={styles.cardTitle}>سند حسابداری</h2>
      <div className={styles.formGrid}>
        <div className="field">
          <label htmlFor="journal-date">تاریخ سند</label>
          <input id="journal-date" type="date" value={date} onChange={(event) => setDate(event.target.value)} disabled={busy} />
        </div>
        <div className="field">
          <label htmlFor="journal-description">شرح سند</label>
          <input id="journal-description" value={description} onChange={(event) => setDescription(event.target.value)} disabled={busy} placeholder="مثلاً خرید نقدی مواد اولیه" />
        </div>
      </div>

      <div className={styles.tableWrap}>
        <table className={styles.table}>
          <thead>
            <tr>
              <th>حساب</th>
              <th>بدهکار</th>
              <th>بستانکار</th>
              <th>شرح ردیف</th>
              <th><span className="visually-hidden">حذف</span></th>
            </tr>
          </thead>
          <tbody>
            {lines.map((line, index) => (
              <tr key={line.key}>
                <td data-label="حساب">
                  <select
                    aria-label={`حساب ردیف ${index + 1}`}
                    value={line.accountId}
                    onChange={(event) => update(line.key, { accountId: event.target.value })}
                    disabled={busy}
                  >
                    <option value="">انتخاب حساب</option>
                    {accounts.map((account) => (
                      <option key={account.id} value={account.id}>{account.code} — {account.name}</option>
                    ))}
                  </select>
                </td>
                <td data-label="بدهکار">
                  <input
                    aria-label={`بدهکار ردیف ${index + 1}`}
                    value={line.debit}
                    onChange={(event) => update(line.key, { debit: event.target.value, credit: event.target.value ? '' : line.credit })}
                    inputMode="numeric"
                    disabled={busy}
                  />
                </td>
                <td data-label="بستانکار">
                  <input
                    aria-label={`بستانکار ردیف ${index + 1}`}
                    value={line.credit}
                    onChange={(event) => update(line.key, { credit: event.target.value, debit: event.target.value ? '' : line.debit })}
                    inputMode="numeric"
                    disabled={busy}
                  />
                </td>
                <td data-label="شرح ردیف">
                  <input
                    aria-label={`شرح ردیف ${index + 1}`}
                    value={line.description}
                    onChange={(event) => update(line.key, { description: event.target.value })}
                    disabled={busy}
                  />
                </td>
                <td>
                  <button
                    type="button"
                    className="button button-ghost button-icon"
                    onClick={() => setLines((current) => current.filter((item) => item.key !== line.key))}
                    disabled={busy || lines.length <= 2}
                    aria-label={`حذف ردیف ${index + 1}`}
                  >
                    <Trash2 aria-hidden="true" />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className={styles.journalFoot}>
        <button type="button" className="button button-secondary" onClick={() => setLines((current) => [...current, newLine(accounts[0]?.id)])} disabled={busy}>
          <Plus aria-hidden="true" />
          ردیف تازه
        </button>
        <div className={styles.totals}>
          <span>جمع بدهکار: <strong>{formatNumber(totalDebit)}</strong></span>
          <span>جمع بستانکار: <strong>{formatNumber(totalCredit)}</strong></span>
          <span className={balanced ? styles.positive : styles.negative}>
            {balanced ? 'سند متوازن است' : 'سند متوازن نیست'}
          </span>
        </div>
      </div>

      <label className={styles.checkbox}>
        <input type="checkbox" checked={post} onChange={(event) => setPost(event.target.checked)} disabled={busy} />
        <span>ثبت نهایی و اعمال در تراز آزمایشی</span>
      </label>

      {error && <p className={styles.error} role="alert">{error}</p>}
      <div className={styles.formActions}>
        <button type="submit" className="button" disabled={busy}>
          {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
          ثبت سند
        </button>
      </div>
    </form>
  );
}
