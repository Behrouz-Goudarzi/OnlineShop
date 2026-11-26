export interface NavLinkItem {
  to: string;
  label: string;
  icon: string;
  hint?: string;
  end?: boolean;
}

/**
 * One list for the side navigation, the mobile "more" sheet and the screen titles.
 * The header no longer repeats these links; it only keeps search, theme and the cart.
 */
export const mainLinks: NavLinkItem[] = [
  { to: '/', label: 'خانه', icon: '🏠', hint: 'تازه‌ترین پیشنهادها و استوری‌ها', end: true },
  { to: '/categories', label: 'دسته‌بندی‌ها', icon: '🧺', hint: 'خوار و بار، خشکبار و ادویه‌جات' },
  { to: '/search', label: 'فروشگاه', icon: '🛍️', hint: 'همهٔ محصولات با فیلتر قیمت' },
  { to: '/offers', label: 'پیشنهادهای ویژه', icon: '🏷️', hint: 'کالاهای دارای تخفیف' },
  { to: '/stories', label: 'دستور پخت‌ها', icon: '🍲', hint: 'استوری‌های آشپزی با پکیج مواد' },
  { to: '/wishlist', label: 'ذخیره‌شده‌ها', icon: '❤️', hint: 'کالاهایی که نگه داشته‌اید' },
  { to: '/compare', label: 'مقایسه', icon: '⚖️', hint: 'مقایسهٔ قیمت و وزن' },
  { to: '/about', label: 'درباره ما', icon: '🌿', hint: 'داستان فروشگاه و شیوهٔ کار ما' },
  { to: '/contact', label: 'ارتباط با ما', icon: '✉️', hint: 'تلفن، ایمیل و فرم پیام' }
];

/** Personal destinations that belong in the sheet, not in the main rail. */
export const accountLinks: NavLinkItem[] = [
  { to: '/account', label: 'حساب کاربری', icon: '👤' },
  { to: '/orders', label: 'سفارش‌های من', icon: '📦' },
  { to: '/cart', label: 'سبد خرید', icon: '🛒' }
];

/** A readable title for the recent-screens stack, derived from the address. */
export function screenFor(pathname: string): { title: string; icon: string } {
  const exact = mainLinks.find((link) => (link.end ? pathname === link.to : pathname === link.to));
  if (exact) return { title: exact.label, icon: exact.icon };
  const section = mainLinks.find((link) => link.to !== '/' && pathname.startsWith(`${link.to}/`));
  if (section) return { title: section.label, icon: section.icon };
  if (pathname.startsWith('/products/')) return { title: 'جزئیات محصول', icon: '📦' };
  if (pathname.startsWith('/categories/')) return { title: 'محصولات دسته', icon: '🧺' };
  if (pathname.startsWith('/stories/')) return { title: 'استوری آشپزی', icon: '🍲' };
  if (pathname.startsWith('/pages/')) return { title: 'صفحهٔ محتوا', icon: '📄' };
  return { title: 'صفحهٔ فروشگاه', icon: '•' };
}
