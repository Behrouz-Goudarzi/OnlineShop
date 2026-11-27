export const accountTypeOptions = [
  { value: 1, label: 'دارایی' },
  { value: 2, label: 'بدهی' },
  { value: 3, label: 'سرمایه' },
  { value: 4, label: 'درآمد' },
  { value: 5, label: 'هزینه' }
] as const;

export const accountTypeLabels: Record<string, string> = {
  Asset: 'دارایی',
  Liability: 'بدهی',
  Equity: 'سرمایه',
  Revenue: 'درآمد',
  Expense: 'هزینه'
};

export function accountTypeLabel(type: string): string {
  return accountTypeLabels[type] ?? type;
}
