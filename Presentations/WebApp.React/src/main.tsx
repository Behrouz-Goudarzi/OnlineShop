import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import { App } from './App';
import { API_BASE_URL } from './api/config';
import { AuthProvider } from './auth/AuthProvider';
import { SearchOverlayProvider } from './components/search/SearchOverlay';
import { StoryViewerProvider } from './components/story/StoryViewerProvider';
import { ToastProvider } from './components/ui/ToastProvider';
import { CartProvider } from './state/CartProvider';
import { CompareProvider } from './state/CompareProvider';
import { HistoryTrailProvider } from './state/HistoryTrailProvider';
import { RecentScreensProvider } from './state/RecentScreensProvider';
import { SiteProvider } from './state/SiteProvider';
import { ThemeProvider } from './state/ThemeProvider';
import { WishlistProvider } from './state/WishlistProvider';
// Shared design system: the same tokens and .ds-* components the admin uses.
import '../../design-system/tokens.css';
import '../../design-system/components.css';
import './styles/base.css';
import './styles/tokens.css';
import './styles/utilities.css';
import './styles/layout.css';
import './styles/components.css';
import './styles/ui.css';
import './styles/glass.css';
import './styles/interaction.css';
import './styles/navigation.css';
import './styles/stories.css';
import './styles/seo.css';
import './styles/tailwind.css';
import './styles/neumorphism.css';

const container = document.getElementById('root');
if (!container) throw new Error('Root element #root is missing from index.html.');

// Warm the API connection before the first data request; it shortens LCP on product pages.
for (const rel of ['preconnect', 'dns-prefetch']) {
  const link = document.createElement('link');
  link.rel = rel;
  link.href = API_BASE_URL;
  if (rel === 'preconnect') link.crossOrigin = 'anonymous';
  document.head.appendChild(link);
}

createRoot(container).render(
  <StrictMode>
    <BrowserRouter>
      <ThemeProvider>
        <SiteProvider>
          <AuthProvider>
            <CartProvider>
              <WishlistProvider>
                <CompareProvider>
                  <RecentScreensProvider>
                    <HistoryTrailProvider>
                      <SearchOverlayProvider>
                        <ToastProvider>
                          <StoryViewerProvider>
                            <App />
                          </StoryViewerProvider>
                        </ToastProvider>
                      </SearchOverlayProvider>
                    </HistoryTrailProvider>
                  </RecentScreensProvider>
                </CompareProvider>
              </WishlistProvider>
            </CartProvider>
          </AuthProvider>
        </SiteProvider>
      </ThemeProvider>
    </BrowserRouter>
  </StrictMode>
);
