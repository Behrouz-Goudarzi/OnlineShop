/** Mirrors Services/Shipping contracts. DeliveryType and DayOfWeek travel as numbers. */
export const DeliveryType = { courier: 1, post: 2, pickup: 3 } as const;

export interface ShippingMethodItem {
  id: string;
  name: string;
  code: string;
  description?: string | null;
  deliveryType: number;
  baseFee: number;
  freeOverAmount?: number | null;
  estimatedDays: number;
  active: boolean;
  sortOrder: number;
}

export interface ShippingMethodInput {
  name: string;
  code: string;
  description?: string | null;
  deliveryType: number;
  baseFee: number;
  freeOverAmount?: number | null;
  estimatedDays: number;
  sortOrder: number;
}

export interface ShippingZoneItem {
  id: string;
  name: string;
  code: string;
  province?: string | null;
  city?: string | null;
  active: boolean;
}

export interface ShippingZoneInput {
  name: string;
  code: string;
  province?: string | null;
  city?: string | null;
}

/** TimeSpan fields are JSON strings in "HH:mm:ss" form. */
export interface DeliverySlotItem {
  id: string;
  name: string;
  dayOfWeek?: number | null;
  startTime: string;
  endTime: string;
  capacity: number;
  zoneId?: string | null;
  methodId?: string | null;
  active: boolean;
}

export interface DeliverySlotInput {
  name: string;
  dayOfWeek?: number | null;
  startTime: string;
  endTime: string;
  capacity: number;
  zoneId?: string | null;
  methodId?: string | null;
}
