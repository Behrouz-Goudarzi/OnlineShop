import { lazy, Suspense } from 'react';
import { Route, Routes } from 'react-router-dom';
import { RequireAuth } from './auth/RequireAuth';
import { Shell } from './components/layout/Shell';
import { AccountPage } from './pages/AccountPage';
import { AboutPage } from './pages/AboutPage';
import { ArticlesPage } from './pages/ArticlesPage';
import { BrowsePage } from './pages/BrowsePage';
import { CartPage } from './pages/CartPage';
import { CategoriesPage } from './pages/CategoriesPage';
import { CategoryProductsPage } from './pages/CategoryProductsPage';
import { CheckoutPage } from './pages/CheckoutPage';
import { ComparePage } from './pages/ComparePage';
import { ContactPage } from './pages/ContactPage';
import { ContentPage } from './pages/ContentPage';
import { HomePage } from './pages/HomePage';
import { LoginPage } from './pages/LoginPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { OffersPage } from './pages/OffersPage';
import { OrdersPage } from './pages/OrdersPage';
import { PaymentCallbackPage } from './pages/PaymentCallbackPage';
import { ReturnsPage } from './pages/ReturnsPage';
import { StoryRoute } from './pages/StoryRoute';
import { StoriesPage } from './pages/StoriesPage';
import { ProductDetailsPage } from './pages/ProductDetailsPage';
import { WishlistPage } from './pages/WishlistPage';

// The Markdown renderer is only needed by the editor and the policy pages, so it stays out
// of the storefront's first load.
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
    <Routes>
      <Route element={<Shell />}>
        <Route index element={<HomePage />} />
        <Route path="categories" element={<CategoriesPage />} />
        <Route path="categories/:categoryId" element={<CategoryProductsPage />} />
        <Route path="search" element={<BrowsePage />} />
        <Route path="offers" element={<OffersPage />} />
        <Route path="products/:productId" element={<ProductDetailsPage />} />
        <Route path="cart" element={<CartPage />} />
        <Route path="compare" element={<ComparePage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="about" element={<AboutPage />} />
        <Route path="articles" element={<ArticlesPage />} />
        <Route path="contact" element={<ContactPage />} />
        <Route path="pages/:slug" element={<ContentPage />} />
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
  );
}
