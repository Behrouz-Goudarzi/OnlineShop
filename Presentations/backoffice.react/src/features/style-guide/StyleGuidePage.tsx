import { useState } from 'react';
import { Command, FilePlus2, Monitor, Moon, Plus, Save, Sun, Trash2 } from 'lucide-react';
import {
  Badge,
  Button,
  Card,
  CommandPalette,
  ConfirmDialog,
  DataTable,
  DatePicker,
  Drawer,
  Dropdown,
  EmptyState,
  IconButton,
  Modal,
  SavedViews,
  SelectField,
  StatTile,
  Stepper,
  Switch,
  Tabs,
  TextAreaField,
  TextField,
  Tooltip,
  type Column
} from '../../components/ds';
import { useToast } from '../../components/ui/ToastProvider';
import { useSavedViews } from '../../lib/savedViews';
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
  { id: '3', name: 'عسل درشت', price: 165_000, stock: 48 }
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
  },
  {
    key: 'margin',
    header: 'حاشیهٔ سود (پنهان)',
    align: 'end',
    hiddenByDefault: true,
    render: () => '۲۲٪'
  }
];

function today(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

/**
 * Living style guide for the shared design system. Every control is rendered in the current
 * theme so a reviewer can check contrast and states without reading CSS. A new component is
 * not done until it appears here (design-system README, rule 3).
 */
export function StyleGuidePage() {
  const { preference, setPreference } = useTheme();
  const { notify } = useToast();
  const { views, save, remove } = useSavedViews<{ status: string }>('onlineshop.styleguide.views');

  const [tab, setTab] = useState('buttons');
  const [modalOpen, setModalOpen] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [category, setCategory] = useState<string | null>(null);
  const [quantity, setQuantity] = useState(500);
  const [date, setDate] = useState(today);
  const [selected, setSelected] = useState<string[]>([]);
  const [enabled, setEnabled] = useState(true);
  const [email, setEmail] = useState('');

  const ThemeIcon = preference === 'dark' ? Moon : preference === 'light' ? Sun : Monitor;

  return (
    <div style={{ display: 'grid', gap: 'var(--ds-space-5)' }}>
      <Card
        title="راهنمای ظاهر"
        actions={
          <Tooltip text="چرخش بین روشن، تاریک و سیستم">
            <Button
              icon={<ThemeIcon size={18} aria-hidden="true" />}
              onClick={() => setPreference(preference === 'system' ? 'light' : preference === 'light' ? 'dark' : 'system')}
            >
              تغییر پوسته
            </Button>
          </Tooltip>
        }
      >
        <p>
          همهٔ اجزای این صفحه از پکیج مشترک <code>Presentations/design-system</code> می‌آیند؛ همان
          توکن‌ها و همان کلاس‌ها در فروشگاه هم استفاده می‌شوند. نئومورفیسم روی کنترل‌ها و شیشه روی
          لایه‌ها (هدر، کشو، منو، پیام) اعمال شده است.
        </p>
      </Card>

      <div style={{ display: 'grid', gap: 'var(--ds-space-4)', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))' }}>
        <StatTile label="فروش امروز" value="۴۸۲ میلیون" delta={{ text: '۱۲٪ بیشتر از دیروز', direction: 'up' }} />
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
                  در هر صفحه تنها یک دکمهٔ اصلی وجود دارد؛ بقیه ثانویه یا شفاف‌اند. حالت فشرده تا
                  زمانی که دکمه رها نشود حفظ می‌شود.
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
                  <TextField label="نام کالا" placeholder="مثلاً عسل درشت" required hint="نامی که در فروشگاه دیده می‌شود." />
                  <TextField
                    label="ایمیل"
                    value={email}
                    onChange={(event) => setEmail(event.target.value)}
                    error={email.length > 0 && !email.includes('@') ? 'ایمیل معتبر نیست.' : null}
                    hint="اعتبارسنجی هم‌زمان با تایپ نمایش داده می‌شود."
                  />
                  <Dropdown
                    label="دستهٔ کالا"
                    value={category}
                    onChange={setCategory}
                    options={[
                      { value: 'dry', label: 'خشکبار', description: 'آجیل و خشکبار' },
                      { value: 'spice', label: 'ادویه‌جات', description: 'زعفران، فلفل و …' },
                      { value: 'legume', label: 'حبوبات' }
                    ]}
                    hint="منوی شیشه‌ای با پشتیبانی کامل صفحه‌کلید."
                  />
                  <SelectField label="واحد فروش" defaultValue="gram">
                    <option value="gram">گرم / کیلوگرم</option>
                    <option value="piece">عددی</option>
                  </SelectField>
                  <Stepper label="مقدار" value={quantity} onChange={setQuantity} min={100} step={100} unit="گرم" hint={quantity >= 1000 ? `${quantity / 1000} کیلوگرم` : undefined} />
                  <DatePicker label="تاریخ شروع" value={date} onChange={setDate} hint="تاریخ شمسی و میلادی زیر فیلد دیده می‌شود." />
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
                  columnChooser
                  selectedKeys={selected}
                  onSelectionChange={setSelected}
                  toolbar={
                    <SavedViews
                      views={views}
                      onApply={(view) => notify(`نمای «${view.name}» اعمال شد.`)}
                      onSave={(name) => save(name, { status: 'Paid' })}
                      onRemove={remove}
                    />
                  }
                  bulkActions={<Button variant="danger" size="sm" icon={<Trash2 size={16} aria-hidden="true" />}>حذف گروهی</Button>}
                />
              </Card>
            )
          },
          {
            id: 'layers',
            label: 'لایه‌ها و کارها',
            content: (
              <Card title="شیشه و لایه‌ها">
                <div style={{ display: 'flex', gap: 'var(--ds-space-3)', flexWrap: 'wrap' }}>
                  <Button variant="primary" onClick={() => setModalOpen(true)}>باز کردن مودال</Button>
                  <Button onClick={() => setDrawerOpen(true)}>باز کردن کشو</Button>
                  <Button onClick={() => setConfirmOpen(true)} icon={<Trash2 size={18} aria-hidden="true" />}>حذف با تأیید</Button>
                  <Button onClick={() => setPaletteOpen(true)} icon={<Command size={18} aria-hidden="true" />}>پالت فرمان (Ctrl+K)</Button>
                  <Button onClick={() => notify('این یک پیام موفق است.', 'success')} icon={<FilePlus2 size={18} aria-hidden="true" />}>نمایش پیام</Button>
                </div>
                <div className="ds-glass" style={{ marginTop: 'var(--ds-space-4)', padding: 'var(--ds-space-5)', borderRadius: 'var(--ds-radius-lg)' }}>
                  این جعبه از توکن‌های شیشه استفاده می‌کند. اگر مرورگر <code>backdrop-filter</code> را
                  پشتیبانی نکند، پس‌زمینه به سطح توپر تغییر می‌کند تا متن خوانا بماند.
                </div>
              </Card>
            )
          },
          {
            id: 'states',
            label: 'حالت‌ها',
            content: (
              <Card title="بارگذاری، خالی و خطا">
                <div style={{ display: 'grid', gap: 'var(--ds-space-3)' }}>
                  <div className="ds-skeleton" style={{ height: 20 }} />
                  <div className="ds-skeleton" style={{ height: 20, width: '70%' }} />
                  <div className="ds-skeleton" style={{ height: 20, width: '45%' }} />
                </div>
                <EmptyState
                  title="هنوز کالایی ثبت نشده"
                  description="با دکمهٔ زیر اولین کالا را اضافه کنید."
                  action={<Button variant="primary" icon={<Plus size={18} aria-hidden="true" />}>افزودن کالا</Button>}
                />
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

      <Drawer open={drawerOpen} title="نمونهٔ کشوی کنار" onClose={() => setDrawerOpen(false)}>
        <p>کشو برای کار سریع است؛ فهرست پشت آن از دست نمی‌رود.</p>
      </Drawer>

      <ConfirmDialog
        open={confirmOpen}
        title="حذف کالا"
        description="این کار بازگشت‌پذیر نیست."
        requireText="حذف"
        confirmLabel="حذف کن"
        onConfirm={() => {
          setConfirmOpen(false);
          notify('کالا حذف شد.', 'success');
        }}
        onClose={() => setConfirmOpen(false)}
      />

      <CommandPalette
        open={paletteOpen}
        onClose={() => setPaletteOpen(false)}
        commands={[
          { id: 'a', label: 'افزودن کالا', group: 'کارها', run: () => notify('کالای تازه.', 'info') },
          { id: 'b', label: 'گزارش فروش', group: 'رفتن به', run: () => notify('گزارش‌ها.', 'info') }
        ]}
      />
    </div>
  );
}
