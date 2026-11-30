import { lazy, Suspense } from 'react';
import { Route, Routes } from 'react-router-dom';
import { AdminLayout } from './layout/AdminLayout';
import { NotFoundPage } from './NotFoundPage';
import { RequireAuth } from '../auth/RequireAuth';
import { RequireRole } from '../auth/RequireRole';
import { Roles } from '../auth/permissions';
import { LoginPage } from '../features/auth/LoginPage';
import { AccountPage } from '../features/auth/AccountPage';
import { OverviewPage } from '../features/home/OverviewPage';
import { CatalogPage } from '../features/catalog/CatalogPage';
import { CategoriesPage } from '../features/catalog/CategoriesPage';
import { OrdersPage } from '../features/orders/OrdersPage';
import { CustomersPage } from '../features/customers/CustomersPage';
import { InventoryPage } from '../features/inventory/InventoryPage';
import { PosPage } from '../features/pos/PosPage';
import { AccountingPage } from '../features/accounting/AccountingPage';
import { PaymentsPage } from '../features/payments/PaymentsPage';
import { ContentPage } from '../features/content/ContentPage';
import { EngagementPage } from '../features/engagement/EngagementPage';
import { AdvertisingPage } from '../features/advertising/AdvertisingPage';
import { SettingsPage } from '../features/settings/SettingsPage';
import { ShippingPage } from '../features/shipping/ShippingPage';
import { StyleGuidePage } from '../features/style-guide/StyleGuidePage';
import { AuditPage } from '../features/audit/AuditPage';
import { CouponsPage } from '../features/promotions/CouponsPage';
import { ErrorBoundary } from '../components/ui/ErrorBoundary';
import { PageLoading } from '../components/ui/PageState';

// The RMA screen is only opened by back-office staff, so it is split out of the initial bundle.
const ReturnsPage = lazy(() => import('../features/returns/ReturnsPage').then((module) => ({ default: module.ReturnsPage })));
// The product editor and the reports screen are the two heaviest feature bundles; neither is on
// the path of a daily order check, so both load on demand.
const ProductEditorPage = lazy(() =>
  import('../features/catalog/ProductEditorPage').then((module) => ({ default: module.ProductEditorPage })));
const ReportsPage = lazy(() =>
  import('../features/reports/ReportsPage').then((module) => ({ default: module.ReportsPage })));

const backOfficeRoles = [Roles.admin, Roles.backOffice];
const warehouseRoles = [Roles.admin, Roles.backOffice, Roles.warehouse];
const cashierRoles = [Roles.admin, Roles.backOffice, Roles.cashier, Roles.supervisor];

export function App() {
  return (
    <ErrorBoundary>
      <Routes>
        <Route path="/login" element={<LoginPage />} />

        <Route element={<RequireAuth><AdminLayout /></RequireAuth>}>
          <Route index element={
            <RequireRole roles={backOfficeRoles}>
              <OverviewPage />
            </RequireRole>
          } />
          <Route path="account" element={<AccountPage />} />
          <Route path="catalog" element={
            <RequireRole roles={backOfficeRoles}>
              <CatalogPage />
            </RequireRole>
          } />
          <Route path="catalog/categories" element={
            <RequireRole roles={backOfficeRoles}>
              <CategoriesPage />
            </RequireRole>
          } />
          <Route path="catalog/new" element={
            <RequireRole roles={backOfficeRoles}>
              <Suspense fallback={<PageLoading />}>
                <ProductEditorPage />
              </Suspense>
            </RequireRole>
          } />
          <Route path="catalog/:productId" element={
            <RequireRole roles={backOfficeRoles}>
              <Suspense fallback={<PageLoading />}>
                <ProductEditorPage />
              </Suspense>
            </RequireRole>
          } />
          <Route path="orders" element={
            <RequireRole roles={backOfficeRoles}>
              <OrdersPage />
            </RequireRole>
          } />
          <Route path="customers" element={
            <RequireRole roles={backOfficeRoles}>
              <CustomersPage />
            </RequireRole>
          } />
          <Route path="inventory" element={
            <RequireRole roles={warehouseRoles} message="میز کار انبار برای نقش‌های انبار و مدیریت در دسترس است.">
              <InventoryPage />
            </RequireRole>
          } />
          <Route path="pos" element={
            <RequireRole roles={cashierRoles} message="صندوق فروش برای نقش صندوقدار و مدیریت در دسترس است.">
              <PosPage />
            </RequireRole>
          } />
          <Route path="accounting" element={
            <RequireRole roles={backOfficeRoles}>
              <AccountingPage />
            </RequireRole>
          } />
          <Route path="payments" element={
            <RequireRole roles={backOfficeRoles}>
              <PaymentsPage />
            </RequireRole>
          } />
          <Route path="content" element={
            <RequireRole roles={backOfficeRoles}>
              <ContentPage />
            </RequireRole>
          } />
          <Route path="engagement" element={
            <RequireRole roles={backOfficeRoles}>
              <EngagementPage />
            </RequireRole>
          } />
          <Route path="advertising" element={
            <RequireRole roles={backOfficeRoles}>
              <AdvertisingPage />
            </RequireRole>
          } />
          <Route path="promotions/coupons" element={
            <RequireRole roles={backOfficeRoles}>
              <CouponsPage />
            </RequireRole>
          } />
          <Route path="returns" element={
            <RequireRole roles={backOfficeRoles}>
              <Suspense fallback={<PageLoading />}>
                <ReturnsPage />
              </Suspense>
            </RequireRole>
          } />
          <Route path="settings" element={
            <RequireRole roles={backOfficeRoles}>
              <SettingsPage />
            </RequireRole>
          } />
          <Route path="shipping" element={
            <RequireRole roles={backOfficeRoles}>
              <ShippingPage />
            </RequireRole>
          } />
          <Route path="reports" element={
            <RequireRole roles={backOfficeRoles}>
              <Suspense fallback={<PageLoading />}>
                <ReportsPage />
              </Suspense>
            </RequireRole>
          } />
          <Route path="audit" element={
            <RequireRole roles={[Roles.admin]}>
              <AuditPage />
            </RequireRole>
          } />
          <Route path="style-guide" element={
            <RequireRole roles={backOfficeRoles}>
              <StyleGuidePage />
            </RequireRole>
          } />
        </Route>

        <Route path="*" element={<NotFoundPage />} />
      </Routes>
    </ErrorBoundary>
  );
}
