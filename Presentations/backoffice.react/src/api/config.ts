/** Base address of the OnlineShop API. Only public values belong in VITE_ variables. */
export const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL ?? 'https://localhost:7126').replace(/\/+$/, '');

if (import.meta.env.PROD && !API_BASE_URL.startsWith('https://')) {
  throw new Error('VITE_API_BASE_URL must use HTTPS in production.');
}

export const APP_NAME = import.meta.env.VITE_APP_NAME ?? 'مدیریت فروشگاه';

/** Endpoint roots in one place, so a route change touches one file. */
export const endpoints = {
  auth: 'api/auth',
  users: 'api/users',
  impersonate: 'api/admin/impersonate',
  catalog: 'api/admin/catalog',
  catalogCommands: 'api/catalog',
  uploads: 'api/admin/uploads',
  orders: 'api/orders',
  inventory: 'api/inventory',
  accounting: 'api/accounting',
  payments: 'api/payments',
  advertising: 'api/admin/advertising',
  content: 'api/admin/content',
  stories: 'api/admin/stories',
  comments: 'api/admin/comments',
  contactMessages: 'api/admin/contact/messages',
  shipping: 'api/admin/shipping',
  siteSettings: 'api/admin/site-settings',
  audit: 'api/admin/audit',
  coupons: 'api/admin/coupons',
  returns: 'api/admin/returns',
  reports: 'api/admin/reports',
  privacy: 'api/admin/customers',
  loyalty: 'api/admin/loyalty',
  wallets: 'api/admin/wallets',
  giftCards: 'api/admin/gift-cards',
  referrals: 'api/admin/referrals',
  abandonedCarts: 'api/admin/abandoned-carts'
} as const;
