import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const tables = [
  ['orders', 'src/features/orders/OrdersPage.module.css', 'src/features/orders/OrdersPage.tsx'],
  ['catalog', 'src/features/catalog/CatalogPage.module.css', 'src/features/catalog/CatalogPage.tsx'],
  ['categories', 'src/features/catalog/CategoriesPage.module.css', 'src/features/catalog/CategoriesPage.tsx'],
  ['inventory', 'src/features/inventory/InventoryPage.module.css', 'src/features/inventory/BalancesPanel.tsx'],
  ['accounting', 'src/features/accounting/AccountingPage.module.css', 'src/features/accounting/AccountsPanel.tsx'],
  ['reports', 'src/features/reports/ReportsPage.module.css', 'src/features/reports/ReportsPage.tsx']
] as const;

describe('mobile table reflow', () => {
  it.each(tables)('%s uses stacked rows with visible labels at narrow widths', (_name, cssPath, componentPath) => {
    const css = readFileSync(cssPath, 'utf8');
    const component = readFileSync(componentPath, 'utf8');
    const mobileStyles = css.slice(css.indexOf('@media (max-width: 720px)'));

    expect(css).toMatch(/@media\s*\(max-width:\s*720px\)/);
    expect(mobileStyles).toContain('.table tr');
    expect(mobileStyles).toContain('display: block');
    expect(mobileStyles).toContain('content: attr(data-label)');
    expect(component).toContain('data-label=');
  });
});

it('customers use the shared accessible data table with a horizontally scrollable mobile container', () => {
  const component = readFileSync('src/features/customers/CustomersPage.tsx', 'utf8');
  const designSystem = readFileSync('../design-system/components.css', 'utf8');

  expect(component).toContain('<DataTable');
  expect(designSystem).toMatch(/\.ds-table-wrap\s*\{[^}]*overflow:\s*auto;/s);
});
