import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

// The storefront talks to the existing OnlineShop API. The dev origin must be listed in
// Presentations/Api/appsettings.Development.json under Cors:Origins.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    strictPort: true,
    // The shared design system lives outside this package root.
    fs: { allow: ['..', '../..'] }
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    rollupOptions: {
      output: {
        // The shell, the icon set and the overlay primitives change at different speeds,
        // so they are cached separately instead of in one large entry chunk.
        manualChunks: {
          'vendor-react': ['react', 'react-dom', 'react-router-dom'],
          'vendor-ui': ['lucide-react', '@floating-ui/react']
        }
      }
    }
  },
  test: { environment: 'jsdom', include: ['src/**/*.test.{ts,tsx}'] }
});
