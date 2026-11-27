import { useCallback, useEffect, useRef, useState } from 'react';
import { Check, Inbox, LoaderCircle, MessageSquare, RefreshCw, X } from 'lucide-react';
import { listComments } from '../../api/resources/engagement/actions/listComments';
import { moderateComment } from '../../api/resources/engagement/actions/moderateComment';
import { listContactMessages } from '../../api/resources/engagement/actions/listContactMessages';
import { handleContactMessage } from '../../api/resources/engagement/actions/handleContactMessage';
import type { ContactMessageItem, ProductCommentItem } from '../../api/resources/engagement/types';
import { EmptyState, PageError, PageLoading } from '../../components/ui/PageState';
import { useToast } from '../../components/ui/ToastProvider';
import { formatDateTime } from '../../lib/format';
import styles from './EngagementPage.module.css';

type TabId = 'comments' | 'messages';
type MessageFilter = 'all' | 'open' | 'handled';

const tabs: Array<{ id: TabId; label: string; icon: typeof MessageSquare }> = [
  { id: 'comments', label: 'نظرات محصول', icon: MessageSquare },
  { id: 'messages', label: 'پیام‌های تماس', icon: Inbox }
];

const messageFilters: Array<{ id: MessageFilter; label: string }> = [
  { id: 'all', label: 'همه' },
  { id: 'open', label: 'در انتظار بررسی' },
  { id: 'handled', label: 'بررسی‌شده' }
];

export function EngagementPage() {
  const { notify } = useToast();
  const [tab, setTab] = useState<TabId>('comments');
  const [comments, setComments] = useState<ProductCommentItem[]>([]);
  const [messages, setMessages] = useState<ContactMessageItem[]>([]);
  const [filter, setFilter] = useState<MessageFilter>('open');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [rowBusy, setRowBusy] = useState<string | null>(null);
  const rowBusyRef = useRef(false);

  const handledParam = filter === 'all' ? undefined : filter === 'handled';

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);
    Promise.all([
      listComments(controller.signal),
      listContactMessages(handledParam, controller.signal)
    ])
      .then(([commentRows, messageRows]) => {
        setComments(commentRows);
        setMessages(messageRows);
      })
      .catch((cause) => {
        if (cause instanceof DOMException && cause.name === 'AbortError') return;
        setError(cause instanceof Error && cause.message ? cause.message : 'بارگذاری نظرات و پیام‌ها انجام نشد.');
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [refreshKey, handledParam]);

  const refresh = useCallback(() => setRefreshKey((key) => key + 1), []);

  const toggleComment = async (comment: ProductCommentItem) => {
    if (rowBusyRef.current) return;
    const action = comment.isApproved ? 'رد' : 'تأیید';
    if (!window.confirm(`${action} نظر «${comment.displayName}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(comment.id);
    try {
      const updated = await moderateComment(comment.id, !comment.isApproved);
      setComments((rows) => rows.map((row) => (row.id === updated.id ? updated : row)));
      notify(`نظر «${comment.displayName}» ${updated.isApproved ? 'تأیید' : 'رد'} شد.`, 'success');
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت نظر انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const toggleMessage = async (message: ContactMessageItem) => {
    if (rowBusyRef.current) return;
    const action = message.isHandled ? 'بازگشت به حالت بررسی‌نشده' : 'علامت‌گذاری به‌عنوان بررسی‌شده';
    if (!window.confirm(`${action} برای پیام «${message.name}» انجام شود؟`)) return;
    rowBusyRef.current = true;
    setRowBusy(message.id);
    try {
      const updated = await handleContactMessage(message.id, !message.isHandled);
      setMessages((rows) => {
        if (handledParam !== undefined && updated.isHandled !== handledParam) {
          return rows.filter((row) => row.id !== updated.id);
        }
        return rows.map((row) => (row.id === updated.id ? updated : row));
      });
      notify(`پیام «${message.name}» ${updated.isHandled ? 'بررسی‌شده' : 'بررسی‌نشده'} شد.`, 'success');
    } catch (cause) {
      notify(cause instanceof Error && cause.message ? cause.message : 'تغییر وضعیت پیام انجام نشد.', 'error');
    } finally {
      rowBusyRef.current = false;
      setRowBusy(null);
    }
  };

  const pendingComments = comments.filter((comment) => !comment.isApproved).length;

  return (
    <div className="page">
      <header className="page-header">
        <div>
          <h1>نظرات و پیام‌ها</h1>
          <p>تأیید یا رد نظرات محصول و پیگیری پیام‌های فرم تماس فروشگاه.</p>
        </div>
        <button type="button" className="button button-secondary" onClick={refresh}>
          <RefreshCw aria-hidden="true" />
          به‌روزرسانی
        </button>
      </header>

      <div className={styles.tabs} role="tablist" aria-label="بخش‌های تعامل با مشتری">
        {tabs.map((item) => {
          const Icon = item.icon;
          const selected = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              role="tab"
              id={`engagement-tab-${item.id}`}
              aria-selected={selected}
              aria-controls="engagement-panel"
              className={`${styles.tab} ${selected ? styles.tabActive : ''}`}
              onClick={() => setTab(item.id)}
            >
              <Icon aria-hidden="true" />
              {item.label}
              {item.id === 'comments' && pendingComments > 0 && (
                <span className={styles.count}>{pendingComments}</span>
              )}
            </button>
          );
        })}
      </div>

      <div id="engagement-panel" role="tabpanel" aria-labelledby={`engagement-tab-${tab}`}>
        {loading ? (
          <PageLoading label="در حال بارگذاری…" />
        ) : error ? (
          <PageError message={error} onRetry={refresh} />
        ) : tab === 'comments' ? (
          comments.length === 0 ? (
            <EmptyState title="نظری ثبت نشده است">نظرات مشتریان پس از ثبت در این فهرست نمایش داده می‌شوند.</EmptyState>
          ) : (
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>نویسنده</th>
                    <th>متن</th>
                    <th>تاریخ</th>
                    <th>وضعیت</th>
                    <th>اقدام</th>
                  </tr>
                </thead>
                <tbody>
                  {comments.map((comment) => (
                    <tr key={comment.id}>
                      <td data-label="نویسنده">{comment.displayName}</td>
                      <td data-label="متن" className={styles.textCell}>{comment.text}</td>
                      <td data-label="تاریخ">{formatDateTime(comment.createdAt)}</td>
                      <td data-label="وضعیت">
                        <span className={`${styles.badge} ${comment.isApproved ? styles.approved : styles.pending}`}>
                          {comment.isApproved ? 'تأییدشده' : 'در انتظار'}
                        </span>
                      </td>
                      <td data-label="اقدام">
                        <div className={styles.rowActions}>
                          <button
                            type="button"
                            className="button button-secondary"
                            disabled={rowBusy === comment.id}
                            onClick={() => toggleComment(comment)}
                          >
                            {rowBusy === comment.id
                              ? <LoaderCircle className={styles.spinner} aria-hidden="true" />
                              : comment.isApproved ? <X aria-hidden="true" /> : <Check aria-hidden="true" />}
                            {comment.isApproved ? 'رد' : 'تأیید'}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        ) : (
          <div className={styles.stack}>
            <div className={styles.filters} role="group" aria-label="فیلتر پیام‌ها">
              {messageFilters.map((item) => (
                <button
                  key={item.id}
                  type="button"
                  aria-pressed={filter === item.id}
                  className={`${styles.filter} ${filter === item.id ? styles.filterActive : ''}`}
                  onClick={() => setFilter(item.id)}
                >
                  {item.label}
                </button>
              ))}
            </div>
            {messages.length === 0 ? (
              <EmptyState title="پیامی در این فیلتر نیست">
                پیام‌های فرم تماس فروشگاه در این بخش نمایش داده می‌شوند.
              </EmptyState>
            ) : (
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>فرستنده</th>
                      <th>موضوع</th>
                      <th>متن</th>
                      <th>تاریخ</th>
                      <th>وضعیت</th>
                      <th>اقدام</th>
                    </tr>
                  </thead>
                  <tbody>
                    {messages.map((message) => (
                      <tr key={message.id}>
                        <td data-label="فرستنده">
                          <span className={styles.sender}>{message.name}</span>
                          <span className={styles.contactLine} dir="ltr">
                            {message.phone || message.email || '—'}
                          </span>
                        </td>
                        <td data-label="موضوع">{message.subject || '—'}</td>
                        <td data-label="متن" className={styles.textCell}>{message.text}</td>
                        <td data-label="تاریخ">{formatDateTime(message.createdAt)}</td>
                        <td data-label="وضعیت">
                          <span className={`${styles.badge} ${message.isHandled ? styles.approved : styles.pending}`}>
                            {message.isHandled ? 'بررسی‌شده' : 'در انتظار'}
                          </span>
                        </td>
                        <td data-label="اقدام">
                          <div className={styles.rowActions}>
                            <button
                              type="button"
                              className="button button-secondary"
                              disabled={rowBusy === message.id}
                              onClick={() => toggleMessage(message)}
                            >
                              {rowBusy === message.id
                                ? <LoaderCircle className={styles.spinner} aria-hidden="true" />
                                : message.isHandled ? <X aria-hidden="true" /> : <Check aria-hidden="true" />}
                              {message.isHandled ? 'بررسی‌نشده' : 'بررسی شد'}
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
