import type { IconName } from '../icons/Icon';

export interface NavLinkItem {
  to: string;
  label: string;
  icon: IconName;
  hint?: string;
  end?: boolean;
}

/**
 * One list for the side navigation, the mobile "more" sheet and the screen titles.
 * The header no longer repeats these links; it only keeps search, theme and the cart.
 */
export const mainLinks: NavLinkItem[] = [
  { to: '/', label: 'خانه', icon: 'Home', hint: 'تازه‌ترین پیشنهادها و استوری‌ها', end: true },
  { to: '/categories', label: 'دسته‌بندی‌ها', icon: 'Basket', hint: 'خوار و بار، خشکبار و ادویه‌جات' },
  { to: '/search', label: 'فروشگاه', icon: 'Shop', hint: 'همهٔ محصولات با فیلتر قیمت' },
  { to: '/offers', label: 'پیشنهادهای ویژه', icon: 'Tag', hint: 'کالاهای دارای تخفیف' },
  { to: '/stories', label: 'دستور پخت‌ها', icon: 'Recipes', hint: 'استوری‌های آشپزی با پکیج مواد' },
  { to: '/wishlist', label: 'ذخیره‌شده‌ها', icon: 'Heart', hint: 'کالاهایی که نگه داشته‌اید' },
  { to: '/compare', label: 'مقایسه', icon: 'Compare', hint: 'مقایسهٔ قیمت و وزن' },
  { to: '/about', label: 'درباره ما', icon: 'Leaf', hint: 'داستان فروشگاه و شیوهٔ کار ما' },
  { to: '/contact', label: 'ارتباط با ما', icon: 'Mail', hint: 'تلفن، ایمیل و فرم پیام' }
];

/** Personal destinations that belong in the sheet, not in the main rail. */
export const accountLinks: NavLinkItem[] = [
  { to: '/account', label: 'حساب کاربری', icon: 'Account' },
  { to: '/orders', label: 'سفارش‌های من', icon: 'Box' },
  { to: '/cart', label: 'سبد خرید', icon: 'Cart' }
];

export interface ScreenInfo {
  title: string;
  icon: IconName;
  description: string;
}

/** Fixed pages that are not in the main rail but still need a readable title in the trail. */
const fixedScreens: Record<string, ScreenInfo> = {
  '/rules': { title: 'قوانین خرید', icon: 'Page', description: 'شرایط سفارش، ارسال و بازگشت کالا' },
  '/faq': { title: 'پرسش‌های متداول', icon: 'Page', description: 'پاسخ کوتاه به سؤال‌های پرتکرار' },
  '/cart': { title: 'سبد خرید', icon: 'Cart', description: 'کالاها و جمع سفارش' },
  '/checkout': { title: 'تکمیل سفارش', icon: 'Cart', description: 'آدرس، ارسال و پرداخت' },
  '/orders': { title: 'سفارش‌های من', icon: 'Box', description: 'پیگیری وضعیت سفارش‌ها' },
  '/account': { title: 'حساب کاربری', icon: 'Account', description: 'پروفایل و نشانی‌ها' },
  '/wishlist': { title: 'ذخیره‌شده‌ها', icon: 'Heart', description: 'کالاهایی که نگه داشته‌اید' },
  '/compare': { title: 'مقایسه', icon: 'Compare', description: 'مقایسهٔ قیمت و وزن' },
  '/offers': { title: 'پیشنهادهای ویژه', icon: 'Tag', description: 'کالاهای دارای تخفیف' },
  '/login': { title: 'ورود', icon: 'Account', description: 'ورود یا ثبت‌نام' },
  '/editor': { title: 'ویرایش محتوا', icon: 'Edit', description: 'نوشتن صفحهٔ محتوا' }
};

/** A readable title, icon and one-line description for the recent-screens stack. */
export function screenFor(pathname: string): ScreenInfo {
  const exact = mainLinks.find((link) => pathname === link.to);
  if (exact) return { title: exact.label, icon: exact.icon, description: exact.hint ?? 'صفحهٔ فروشگاه' };
  const fixed = fixedScreens[pathname];
  if (fixed) return fixed;
  const section = mainLinks.find((link) => link.to !== '/' && pathname.startsWith(link.to + '/'));
  if (section) return { title: section.label, icon: section.icon, description: section.hint ?? 'صفحهٔ فروشگاه' };
  if (pathname.startsWith('/products/'))
    return { title: 'جزئیات محصول', icon: 'Box', description: 'قیمت، وزن و افزودن به سبد' };
  if (pathname.startsWith('/categories/'))
    return { title: 'محصولات دسته', icon: 'Basket', description: 'کالاهای همین دسته‌بندی' };
  if (pathname.startsWith('/stories/'))
    return { title: 'استوری آشپزی', icon: 'Recipes', description: 'دستور پخت و پکیج مواد' };
  if (pathname.startsWith('/pages/'))
    return { title: 'صفحهٔ محتوا', icon: 'Page', description: 'صفحهٔ ثابت فروشگاه' };
  if (pathname.startsWith('/blog/'))
    return { title: 'مقاله', icon: 'Page', description: 'راهنمای خرید و نگهداری' };
  if (pathname.startsWith('/news/'))
    return { title: 'خبر', icon: 'Page', description: 'خبرهای فروشگاه' };
  if (pathname.startsWith('/magazine/'))
    return { title: 'مجله', icon: 'Page', description: 'شماره‌های مجلهٔ فروشگاه' };
  return { title: 'صفحهٔ فروشگاه', icon: 'Store', description: 'ادامهٔ خرید' };
}
