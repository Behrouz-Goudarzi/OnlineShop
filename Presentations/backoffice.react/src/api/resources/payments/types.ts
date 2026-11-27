export interface PaymentChannelItem {
  id: string;
  name: string;
  kind: string;
  provider?: string | null;
  terminalName?: string | null;
  accountingAccountId: string;
}
