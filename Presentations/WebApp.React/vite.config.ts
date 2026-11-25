import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// The storefront talks to the existing OnlineShop API. The dev origin must be listed in
// Presentations/Api/appsettings.Development.json under Cors:Origins.
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true },
  build: { outDir: 'dist', sourcemap: false }
});