/** Base address of the OnlineShop API. */
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7126').replace(/\/+$/, '');

if (import.meta.env.PROD && !API_BASE_URL.startsWith('https://')) {
  throw new Error('VITE_API_BASE_URL must use HTTPS in production.');
}

/** Storefront brand name used in the shell and page titles. */
export const APP_NAME = import.meta.env.VITE_APP_NAME ?? 'حبوبات و خواربار تازه';

/** Endpoint roots, kept in one place so a route change touches one file. */
export const endpoints = {
  auth: 'api/auth',
  products: 'api/catalog/products',
  categories: 'api/catalog/categories',
  cart: 'api/cart',
  checkout: 'api/checkout',
  addresses: 'api/addresses',
  orders: 'api/orders',
  payments: 'api/payments',
  wishlist: 'api/wishlist',
  advertising: 'api/advertising',
  shipping: 'api/shipping',
  content: 'api/content',
  articles: 'api/content/articles',
  stories: 'api/stories',
  siteSettings: 'api/site-settings',
  returns: 'api/returns',
  loyalty: 'api/loyalty'
} as const;
