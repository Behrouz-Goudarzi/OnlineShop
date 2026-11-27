import { useState } from 'react';
import { Monitor, Moon, Plus, Save, Sun, Trash2 } from 'lucide-react';
import {
  Badge,
  Button,
  Card,
  DataTable,
  IconButton,
  Modal,
  SelectField,
  StatTile,
  Switch,
  Tabs,
  TextAreaField,
  TextField,
  Tooltip,
  type Column
} from '../../components/ds';
import { useTheme } from '../../lib/theme';

interface DemoRow {
  id: string;
  name: string;
  price: number;
  stock: number;
}

const demoRows: DemoRow[] = [
  { id: '1', name: 'زعفران سرگل', price: 1_850_000, stock: 12 },
  { id: '2', name: 'برنج هاشمی', price: 780_000, stock: 3 },
  { id: '3', name: 'عدس درشت', price: 165_000, stock: 48 }
];

const columns: Column<DemoRow>[] = [
  { key: 'name', header: 'نام', sortValue: (row) => row.name, render: (row) => row.name },
  {
    key: 'price',
    header: 'قیمت',
    align: 'end',
    sortValue: (row) => row.price,
    render: (row) => row.price.toLocaleString('fa-IR')
  },
  {
    key: 'stock',
    header: 'موجودی',
    align: 'end',
    sortValue: (row) => row.stock,
    render: (row) => (row.stock < 5 ? <Badge tone="danger">{row.stock}</Badge> : row.stock)
  }
];

/**
 * Living style guide for the shared design system. Every control is rendered in the
 * current theme so a reviewer can check contrast and states without reading CSS.
 */
export function StyleGuidePage() {
  const { preference, setPreference } = useTheme();
  const [tab, setTab] = useState('buttons');
  const [modalOpen, setModalOpen] = useState(false);
  const [enabled, setEnabled] = useState(true);
  const [email, setEmail] = useState('');

  const ThemeIcon = preference === 'dark' ? Moon : preference === 'light' ? Sun : Monitor;

  return (
    <div style={{ display: 'grid', gap: 'var(--ds-space-5)' }}>
      <Card
        title="راهنمای ظاهر"
        actions={
          <div style={{ display: 'flex', gap: 'var(--ds-space-2)' }}>
            <Tooltip text="چرخش بین روشن، تاریک و سیستم">
              <Button
                icon={<ThemeIcon size={18} aria-hidden="true" />}
                onClick={() =>
                  setPreference(preference === 'system' ? 'light' : preference === 'light' ? 'dark' : 'system')
                }
              >
                تغییر پوسته
              </Button>
            </Tooltip>
          </div>
        }
      >
        <p>
          همهٔ اجزای این صفحه از پکیج مشترک <code>Presentations/design-system</code> می‌آیند؛ همان توکن‌ها و
          همان کلاس‌ها در فروشگاه هم استفاده می‌شوند. نئومورفیسم روی کنترل‌ها و شیشه روی لایه‌ها اعمال شده است.
        </p>
      </Card>

      <div style={{ display: 'grid', gap: 'var(--ds-space-4)', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))' }}>
        <StatTile label="فروش امروز" value="۴۸٫۲ میلیون" delta={{ text: '۱۲٪ بیشتر از دیروز', direction: 'up' }} />
        <StatTile label="سفارش‌های در انتظار ارسال" value="۲۳" delta={{ text: '۵ مورد جدید', direction: 'up' }} />
        <StatTile label="کالاهای کم‌موجود" value="۷" delta={{ text: '۲ مورد بحرانی', direction: 'down' }} />
      </div>

      <Tabs
        label="بخش‌های راهنما"
        activeId={tab}
        onChange={setTab}
        items={[
          {
            id: 'buttons',
            label: 'دکمه‌ها',
            content: (
              <Card title="دکمه‌ها">
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 'var(--ds-space-3)' }}>
                  <Button variant="primary" icon={<Save size={18} aria-hidden="true" />}>ذخیره</Button>
                  <Button variant="secondary">ثانویه</Button>
                  <Button variant="ghost">شفاف</Button>
                  <Button variant="danger" icon={<Trash2 size={18} aria-hidden="true" />}>حذف</Button>
                  <Button variant="primary" loading>در حال ذخیره</Button>
                  <Button variant="primary" disabled>غیرفعال</Button>
                  <IconButton label="افزودن" icon={<Plus size={18} aria-hidden="true" />} />
                </div>
                <p className="ds-hint" style={{ marginTop: 'var(--ds-space-4)' }}>
                  در هر صفحه تنها یک دکمهٔ اصلی وجود دارد؛ بقیه ثانویه یا شفاف‌اند. حالت فشرده تا زمانی که
                  دکمه رها نشود حفظ می‌شود.
                </p>
              </Card>
            )
          },
          {
            id: 'forms',
            label: 'فرم‌ها',
            content: (
              <Card title="فیلدها">
                <div style={{ display: 'grid', gap: 'var(--ds-space-4)', maxWidth: 480 }}>
                  <TextField label="نام کالا" placeholder="مثلاً عدس درشت" required hint="نامی که در فروشگاه دیده می‌شود." />
                  <TextField
                    label="ایمیل"
                    value={email}
                    onChange={(event) => setEmail(event.target.value)}
                    error={email.length > 0 && !email.includes('@') ? 'ایمیل معتبر نیست.' : null}
                    hint="اعتبارسنجی هم‌زمان با تایپ نمایش داده می‌شود."
                  />
                  <SelectField label="دسته‌بندی" defaultValue="dry">
                    <option value="dry">خشکبار</option>
                    <option value="spice">ادویه‌جات</option>
                    <option value="legume">حبوبات</option>
                  </SelectField>
                  <TextAreaField label="توضیحات" rows={4} placeholder="توضیح کوتاه محصول" />
                  <Switch label="نمایش در صفحهٔ اصلی" checked={enabled} onChange={setEnabled} hint="فقط برای کالاهای منتشرشده." />
                  <label className="ds-check">
                    <input type="checkbox" defaultChecked />
                    <span>ارسال رایگان برای سفارش بالای یک میلیون</span>
                  </label>
                </div>
              </Card>
            )
          },
          {
            id: 'data',
            label: 'جدول و نشان‌ها',
            content: (
              <Card title="جدول داده">
                <div style={{ display: 'flex', gap: 'var(--ds-space-2)', marginBottom: 'var(--ds-space-4)', flexWrap: 'wrap' }}>
                  <Badge>عادی</Badge>
                  <Badge tone="success">منتشرشده</Badge>
                  <Badge tone="warning">در انتظار</Badge>
                  <Badge tone="danger">کم‌موجود</Badge>
                  <Badge tone="info">پیش‌نویس</Badge>
                  <Badge tone="accent">ویژه</Badge>
                </div>
                <DataTable
                  caption="نمونهٔ جدول کالا"
                  columns={columns}
                  rows={demoRows}
                  rowKey={(row) => row.id}
                  initialSort={{ key: 'price', direction: 'desc' }}
                />
              </Card>
            )
          },
          {
            id: 'layers',
            label: 'لایه‌ها',
            content: (
              <Card title="شیشه و لایه‌ها">
                <div style={{ display: 'flex', gap: 'var(--ds-space-3)', flexWrap: 'wrap' }}>
                  <Button variant="primary" onClick={() => setModalOpen(true)}>باز کردن مودال</Button>
                  <Tooltip text="این یک راهنمای کوتاه است">
                    <Button>نگه‌داشتن موس</Button>
                  </Tooltip>
                </div>
                <div className="ds-glass" style={{ marginTop: 'var(--ds-space-4)', padding: 'var(--ds-space-5)', borderRadius: 'var(--ds-radius-lg)' }}>
                  این جعبه از توکن‌های شیشه استفاده می‌کند. اگر مرورگر <code>backdrop-filter</code> را پشتیبانی نکند،
                  پس‌زمینه به سطح توپر تغییر می‌کند تا متن خوانا بماند.
                </div>
              </Card>
            )
          },
          {
            id: 'states',
            label: 'حالت‌ها',
            content: (
              <Card title="حالت‌های بارگذاری و خالی">
                <div style={{ display: 'grid', gap: 'var(--ds-space-3)' }}>
                  <div className="ds-skeleton" style={{ height: 20 }} />
                  <div className="ds-skeleton" style={{ height: 20, width: '70%' }} />
                  <div className="ds-skeleton" style={{ height: 20, width: '45%' }} />
                </div>
                <div className="ds-empty" style={{ marginTop: 'var(--ds-space-4)' }}>
                  <p className="ds-empty__title">هنوز کالایی ثبت نشده</p>
                  <p>با دکمهٔ زیر اولین کالا را اضافه کنید.</p>
                  <Button variant="primary" icon={<Plus size={18} aria-hidden="true" />}>افزودن کالا</Button>
                </div>
              </Card>
            )
          }
        ]}
      />

      <Modal
        open={modalOpen}
        title="نمونهٔ مودال شیشه‌ای"
        onClose={() => setModalOpen(false)}
        footer={
          <>
            <Button onClick={() => setModalOpen(false)}>انصراف</Button>
            <Button variant="primary" onClick={() => setModalOpen(false)}>تأیید</Button>
          </>
        }
      >
        <p>با کلید Escape هم بسته می‌شود و فوکوس به دکمهٔ قبلی برمی‌گردد.</p>
      </Modal>
    </div>
  );
}
