import { NavLink } from 'react-router-dom';

const items = [
  { to: '/', label: 'خانه', icon: '🏠', end: true },
  { to: '/categories', label: 'دسته‌ها', icon: '🧺' },
  { to: '/offers', label: 'پیشنهاد', icon: '🏷️' },
  { to: '/wishlist', label: 'ذخیره', icon: '❤️' },
  { to: '/account', label: 'حساب', icon: '👤' }
];

export function BottomNav() {
  return (
    <nav className="bottom-navigation" aria-label="ناوبری موبایل">
      {items.map((item) => (
        <NavLink key={item.to} to={item.to} end={item.end} className={({ isActive }) => (isActive ? 'active' : undefined)}>
          <span aria-hidden="true">{item.icon}</span>
          <small>{item.label}</small>
        </NavLink>
      ))}
    </nav>
  );
}
