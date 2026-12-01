import type { ComponentType, SVGProps } from 'react';
import { Calculator, House, Package, ShoppingCart } from 'lucide-react';

export interface MobileTab {
  to: string;
  label: string;
  icon: ComponentType<SVGProps<SVGSVGElement>>;
  end?: boolean;
}

const primaryTabs: MobileTab[] = [
  { to: '/', label: 'خانه', icon: House, end: true },
  { to: '/orders', label: 'سفارش‌ها', icon: ShoppingCart },
  { to: '/pos', label: 'صندوق', icon: Calculator },
  { to: '/inventory', label: 'انبار', icon: Package }
];

export function getMobilePrimaryTabs(availableRoutes: ReadonlySet<string>): MobileTab[] {
  return primaryTabs.filter((tab) => availableRoutes.has(tab.to));
}
