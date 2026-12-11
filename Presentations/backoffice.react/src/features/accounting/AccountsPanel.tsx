import { useRef, useState, type FormEvent } from 'react';
import { LoaderCircle } from 'lucide-react';
import { createAccount } from '../../api/resources/accounting/actions/createAccount';
import type { AccountItem } from '../../api/resources/accounting/types';
import { EmptyState } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { accountTypeLabel, accountTypeOptions } from './accountingLabels';
import styles from './AccountingPage.module.css';

export function AccountsPanel({ accounts, onChanged }: { accounts: AccountItem[]; onChanged: () => void }) {
  const { notify } = useToast();
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [type, setType] = useState<number>(accountTypeOptions[0].value);
  const [parentId, setParentId] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const busyRef = useRef(false);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (busyRef.current) return;
    setError(null);
    if (!code.trim()) { setError('کد حساب الزامی است.'); return; }
    if (!name.trim()) { setError('نام حساب الزامی است.'); return; }

    busyRef.current = true;
    setBusy(true);
    try {
      await createAccount({ code: code.trim(), name: name.trim(), type, parentId: parentId || null });
      notify(`حساب «${name.trim()}» ساخته شد.`, 'success');
      setCode('');
      setName('');
      setParentId('');
      onChanged();
    } catch (cause) {
      setError(cause instanceof Error && cause.message ? cause.message : 'ساخت حساب انجام نشد.');
    } finally {
      busyRef.current = false;
      setBusy(false);
    }
  };

  return (
    <div className={styles.stack}>
      <form className={styles.card} onSubmit={submit} aria-label="ساخت حساب" noValidate>
        <h2 className={styles.cardTitle}>حساب تازه</h2>
        <div className={styles.formGrid}>
          <div className="field">
            <label htmlFor="account-code">کد حساب</label>
            <input id="account-code" value={code} onChange={(event) => setCode(event.target.value)} dir="ltr" disabled={busy} placeholder="مثلاً 1101" />
          </div>
          <div className="field">
            <label htmlFor="account-name">نام حساب</label>
            <input id="account-name" value={name} onChange={(event) => setName(event.target.value)} disabled={busy} />
          </div>
          <div className="field">
            <label htmlFor="account-type">نوع</label>
            <select id="account-type" value={type} onChange={(event) => setType(Number(event.target.value))} disabled={busy}>
              {accountTypeOptions.map((option) => (
                <option key={option.value} value={option.value}>{option.label}</option>
              ))}
            </select>
          </div>
          <div className="field">
            <label htmlFor="account-parent">حساب والد (اختیاری)</label>
            <select id="account-parent" value={parentId} onChange={(event) => setParentId(event.target.value)} disabled={busy}>
              <option value="">بدون والد</option>
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>{account.code} — {account.name}</option>
              ))}
            </select>
          </div>
        </div>
        {error && <p className={styles.error} role="alert">{error}</p>}
        <div className={styles.formActions}>
          <button type="submit" className="button" disabled={busy}>
            {busy && <LoaderCircle className={styles.spinner} aria-hidden="true" />}
            ساخت حساب
          </button>
        </div>
      </form>

      {accounts.length === 0 ? (
        <EmptyState title="حسابی ثبت نشده است">برای ثبت سند، ابتدا حساب‌های دفتر کل را بسازید.</EmptyState>
      ) : (
        <div className={styles.tableWrap}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>کد</th>
                <th>نام</th>
                <th>نوع</th>
                <th>والد</th>
              </tr>
            </thead>
            <tbody>
              {accounts.map((account) => (
                <tr key={account.id}>
                  <td data-label="کد" dir="ltr">{account.code}</td>
                  <td data-label="نام">
                    {account.name}<span className="visually-hidden">، شناسه حساب {account.id}</span>
                  </td>
                  <td data-label="نوع">{accountTypeLabel(account.type)}</td>
                  <td data-label="والد">
                    {account.parentId
                      ? accounts.find((item) => item.id === account.parentId)?.name ?? '—'
                      : '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
