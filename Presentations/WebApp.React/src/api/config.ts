/** Base address of the OnlineShop API. */
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7126').replace(/\/+$/, '');

/** Storefront brand name used in the shell and page titles. */
export const APP_NAME = import.meta.env.VITE_APP_NAME ?? 'حبوبات و خواربار تازه';

/** Endpoint roots, kept in one place so a route change touches one file. */
export const endpoints = {
  auth: 'api/auth',
  products: 'api/catalog/products',
  categories: 'api/catalog/categories',
  cart: 'api/cart',
  orders: 'api/orders',
  payments: 'api/payments',
  promotions: 'api/promotions',
  addresses: 'api/addresses',
  deliverySlots: 'api/delivery/slots',
  wishlist: 'api/wishlist',
  advertising: 'api/advertising',
  shipping: 'api/shipping',
  content: 'api/content',
  stories: 'api/stories',
  siteSettings: 'api/site-settings'
} as const;
