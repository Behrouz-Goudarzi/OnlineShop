/// <reference types="vitest/config" />
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { VitePWA } from 'vite-plugin-pwa';

export default defineConfig({
  plugins: [react(), VitePWA({
    strategies: 'injectManifest',
    srcDir: 'src',
    filename: 'sw.ts',
    injectRegister: false,
    registerType: 'prompt',
    manifest: {
      id: '/',
      name: 'پنل مدیریت فروشگاه حبوبات',
      short_name: 'مدیریت فروشگاه',
      description: 'مدیریت فروش، سفارش‌ها و انبار فروشگاه',
      lang: 'fa',
      dir: 'rtl',
      start_url: '/',
      scope: '/',
      display: 'standalone',
      display_override: ['window-controls-overlay', 'standalone'],
      theme_color: '#0f766e',
      background_color: '#f8fafc',
      categories: ['business', 'productivity'],
      icons: [
        { src: '/icons/icon-192.png', sizes: '192x192', type: 'image/png', purpose: 'any' },
        { src: '/icons/icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any' },
        { src: '/icons/icon-maskable-512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' }
      ],
      shortcuts: [
        { name: 'صندوق فروش', short_name: 'صندوق', url: '/pos', icons: [{ src: '/icons/admin.svg', sizes: 'any' }] },
        { name: 'سفارش‌ها', short_name: 'سفارش‌ها', url: '/orders', icons: [{ src: '/icons/admin.svg', sizes: 'any' }] },
        { name: 'انبار', short_name: 'انبار', url: '/inventory', icons: [{ src: '/icons/admin.svg', sizes: 'any' }] }
      ]
    },
    injectManifest: {
      globPatterns: ['**/*.{js,css,html,svg,webmanifest}'],
      maximumFileSizeToCacheInBytes: 1_000_000
    },
    devOptions: { enabled: false }
  })],
  server: {
    port: 5174,
    strictPort: true,
    // The shared design system lives outside this package root.
    fs: { allow: ['..', '../..'] }
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    rollupOptions: {
      output: {
        // Keep the admin shell small: vendor code changes far less often than feature code.
        manualChunks: {
          'vendor-react': ['react', 'react-dom', 'react-router-dom'],
          'vendor-markdown': ['react-markdown', 'rehype-sanitize']
        }
      }
    }
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/test/setup.ts',
    css: true
  }
});
