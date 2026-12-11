import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { AdminLayout } from './layout/AdminLayout';
import { NotFoundPage } from './NotFoundPage';
import { RequireAuth } from '../auth/RequireAuth';
import { RequireRole } from '../auth/RequireRole';
import { Roles } from '../auth/permissions';
import { LoginPage } from '../features/auth/LoginPage';
import { AccountPage } from '../features/auth/AccountPage';
import { ErrorBoundary } from '../components/ui/ErrorBoundary';
import { PageLoading } from '../components/ui/PageState';
import { useAuth } from '../auth/AuthProvider';

// The RMA screen is only opened by back-office staff, so it is split out of the initial bundle.
const ReturnsPage = lazy(() => import('../features/returns/ReturnsPage').then((module) => ({ default: module.ReturnsPage })));
// Feature screens are route-level chunks so initial navigation does not download the whole admin.
const OverviewPage = lazy(() => import('../features/home/OverviewPage').then((module) => ({ default: module.OverviewPage })));
const CatalogPage = lazy(() => import('../features/catalog/CatalogPage').then((module) => ({ default: module.CatalogPage })));
const CategoriesPage = lazy(() => import('../features/catalog/CategoriesPage').then((module) => ({ default: module.CategoriesPage })));
const OrdersPage = lazy(() => import('../features/orders/OrdersPage').then((module) => ({ default: module.OrdersPage })));
const CustomersPage = lazy(() => import('../features/customers/CustomersPage').then((module) => ({ default: module.CustomersPage })));
const ImpersonationPage = lazy(() => import('../features/customers/ImpersonationPage').then((module) => ({ default: module.ImpersonationPage })));
const InventoryPage = lazy(() => import('../features/inventory/InventoryPage').then((module) => ({ default: module.InventoryPage })));
const PosPage = lazy(() => import('../features/pos/PosPage').then((module) => ({ default: module.PosPage })));
const AccountingPage = lazy(() => import('../features/accounting/AccountingPage').then((module) => ({ default: module.AccountingPage })));
const PaymentsPage = lazy(() => import('../features/payments/PaymentsPage').then((module) => ({ default: module.PaymentsPage })));
const ContentPage = lazy(() => import('../features/content/ContentPage').then((module) => ({ default: module.ContentPage })));
const EngagementPage = lazy(() => import('../features/engagement/EngagementPage').then((module) => ({ default: module.EngagementPage })));
const SupportPage = lazy(() => import('../features/engagement/SupportPage').then((module) => ({ default: module.SupportPage })));
const AdvertisingPage = lazy(() => import('../features/advertising/AdvertisingPage').then((module) => ({ default: module.AdvertisingPage })));
const SettingsPage = lazy(() => import('../features/settings/SettingsPage').then((module) => ({ default: module.SettingsPage })));
const ShippingPage = lazy(() => import('../features/shipping/ShippingPage').then((module) => ({ default: module.ShippingPage })));
const StyleGuidePage = lazy(() => import('../features/style-guide/StyleGuidePage').then((module) => ({ default: module.StyleGuidePage })));
const AuditPage = lazy(() => import('../features/audit/AuditPage').then((module) => ({ default: module.AuditPage })));
const CouponsPage = lazy(() => import('../features/promotions/CouponsPage').then((module) => ({ default: module.CouponsPage })));
const LoyaltyPage = lazy(() => import('../features/loyalty/LoyaltyPage').then((module) => ({ default: module.LoyaltyPage })));
// The product editor and the reports screen are the two heaviest feature bundles; neither is on
// the path of a daily order check, so both load on demand.
const ProductEditorPage = lazy(() =>
  import('../features/catalog/ProductEditorPage').then((module) => ({ default: module.ProductEditorPage })));
const ReportsPage = lazy(() =>
  import('../features/reports/ReportsPage').then((module) => ({ default: module.ReportsPage })));

const backOfficeRoles = [Roles.admin, Roles.backOffice];
const warehouseRoles = [Roles.admin, Roles.backOffice, Roles.warehouse];
const cashierRoles = [Roles.admin, Roles.backOffice, Roles.cashier, Roles.supervisor];

function AccountRoute() {
  const { impersonating } = useAuth();
  return impersonating ? <Navigate to="/impersonation" replace /> : <AccountPage />;
}

export function App() {
  return (
    <ErrorBoundary>
      <Suspense fallback={<PageLoading />}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />

        <Route element={<RequireAuth><AdminLayout /></RequireAuth>}>
          <Route index element={
            <RequireRole roles={backOfficeRoles}>
              <OverviewPage />
            </RequireRole>
          } />
          <Route path="account" element={<AccountRoute />} />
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
          <Route path="impersonation" element={<ImpersonationPage />} />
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
          <Route path="support" element={<RequireRole roles={backOfficeRoles}><SupportPage /></RequireRole>} />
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
          <Route path="loyalty" element={
            <RequireRole roles={backOfficeRoles}>
              <LoyaltyPage />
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
      </Suspense>
    </ErrorBoundary>
  );
}
