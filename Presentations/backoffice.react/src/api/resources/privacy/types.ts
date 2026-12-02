export interface PrivacyCustomer {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  addressCount: number;
}

export interface CustomerAddressView {
  id?: string;
  receiverName: string;
  phone: string | null;
  province: string;
  city: string;
  postalCode?: string;
  line1?: string;
  note?: string;
  isDefault: boolean;
}

export interface PrivacyCustomerDetail {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  phoneNumber: string | null;
  addresses: CustomerAddressView[];
}

export interface RevealedCustomerDetail extends Omit<PrivacyCustomerDetail, 'addresses'> {
  addresses: Array<CustomerAddressView & { postalCode: string; line1: string; note: string | null }>;
}
