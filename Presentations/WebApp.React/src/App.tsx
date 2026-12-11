import { lazy, Suspense } from 'react';
import { Route, Routes } from 'react-router-dom';
import { RequireAuth } from './auth/RequireAuth';
import { Shell } from './components/layout/Shell';
import { HomePage } from './pages/HomePage';

const AccountPage = lazy(() => import('./pages/AccountPage').then((module) => ({ default: module.AccountPage })));
const AboutPage = lazy(() => import('./pages/AboutPage').then((module) => ({ default: module.AboutPage })));
const ArticlesPage = lazy(() => import('./pages/ArticlesPage').then((module) => ({ default: module.ArticlesPage })));
const BrowsePage = lazy(() => import('./pages/BrowsePage').then((module) => ({ default: module.BrowsePage })));
const CartPage = lazy(() => import('./pages/CartPage').then((module) => ({ default: module.CartPage })));
const CategoriesPage = lazy(() => import('./pages/CategoriesPage').then((module) => ({ default: module.CategoriesPage })));
const CategoryProductsPage = lazy(() => import('./pages/CategoryProductsPage').then((module) => ({ default: module.CategoryProductsPage })));
const CheckoutPage = lazy(() => import('./pages/CheckoutPage').then((module) => ({ default: module.CheckoutPage })));
const ComparePage = lazy(() => import('./pages/ComparePage').then((module) => ({ default: module.ComparePage })));
const ContactPage = lazy(() => import('./pages/ContactPage').then((module) => ({ default: module.ContactPage })));
const SupportPage = lazy(() => import('./pages/SupportPage').then((module) => ({ default: module.SupportPage })));
const ContentPage = lazy(() => import('./pages/ContentPage').then((module) => ({ default: module.ContentPage })));
const LoginPage = lazy(() => import('./pages/LoginPage').then((module) => ({ default: module.LoginPage })));
const NotFoundPage = lazy(() => import('./pages/NotFoundPage').then((module) => ({ default: module.NotFoundPage })));
const OffersPage = lazy(() => import('./pages/OffersPage').then((module) => ({ default: module.OffersPage })));
const OrdersPage = lazy(() => import('./pages/OrdersPage').then((module) => ({ default: module.OrdersPage })));
const PaymentCallbackPage = lazy(() => import('./pages/PaymentCallbackPage').then((module) => ({ default: module.PaymentCallbackPage })));
const ReturnsPage = lazy(() => import('./pages/ReturnsPage').then((module) => ({ default: module.ReturnsPage })));
const StoryRoute = lazy(() => import('./pages/StoryRoute').then((module) => ({ default: module.StoryRoute })));
const StoriesPage = lazy(() => import('./pages/StoriesPage').then((module) => ({ default: module.StoriesPage })));
const ProductDetailsPage = lazy(() => import('./pages/ProductDetailsPage').then((module) => ({ default: module.ProductDetailsPage })));
const WishlistPage = lazy(() => import('./pages/WishlistPage').then((module) => ({ default: module.WishlistPage })));

const ContentEditorPage = lazy(() =>
  import('./pages/ContentEditorPage').then((module) => ({ default: module.ContentEditorPage }))
);
const RulesPage = lazy(() => import('./pages/StaticInfoPage').then((module) => ({ default: module.RulesPage })));
const FaqPage = lazy(() => import('./pages/StaticInfoPage').then((module) => ({ default: module.FaqPage })));

function Deferred({ children }: { children: React.ReactNode }) {
  return <Suspense fallback={<p className="muted">در حال بارگذاری…</p>}>{children}</Suspense>;
}

export function App() {
  return (
    <Suspense fallback={<main className="page-body" aria-busy="true" />}>
      <Routes>
        <Route element={<Shell />}>
          <Route index element={<HomePage />} />
          <Route path="categories" element={<CategoriesPage />} />
          <Route path="categories/:categorySlug" element={<CategoryProductsPage />} />
          <Route path="search" element={<BrowsePage />} />
          <Route path="offers" element={<OffersPage />} />
          <Route path="products/:productId" element={<ProductDetailsPage />} />
          <Route path="cart" element={<CartPage />} />
          <Route path="compare" element={<ComparePage />} />
          <Route path="login" element={<LoginPage />} />
          <Route path="about" element={<AboutPage />} />
          <Route path="articles" element={<ArticlesPage />} />
          <Route path="contact" element={<ContactPage />} />
          <Route path="support" element={<RequireAuth><Deferred><SupportPage /></Deferred></RequireAuth>} />
          <Route path="pages/:slug" element={<ContentPage />} />
          <Route path="blog/:slug" element={<ContentPage />} />
          <Route path="news/:slug" element={<ContentPage />} />
          <Route path="magazine/:slug" element={<ContentPage />} />
          <Route path="rules" element={<Deferred><RulesPage /></Deferred>} />
          <Route path="faq" element={<Deferred><FaqPage /></Deferred>} />
          <Route path="stories" element={<StoriesPage />} />
          <Route path="stories/:slug" element={<StoryRoute />} />
          <Route path="checkout" element={<RequireAuth><CheckoutPage /></RequireAuth>} />
          <Route path="payment/callback" element={<PaymentCallbackPage />} />
          <Route path="orders" element={<RequireAuth><OrdersPage /></RequireAuth>} />
          <Route path="returns" element={<RequireAuth><ReturnsPage /></RequireAuth>} />
          <Route path="account" element={<RequireAuth><AccountPage /></RequireAuth>} />
          <Route path="editor" element={<RequireAuth><Deferred><ContentEditorPage /></Deferred></RequireAuth>} />
          <Route path="wishlist" element={<RequireAuth><WishlistPage /></RequireAuth>} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </Suspense>
  );
}
