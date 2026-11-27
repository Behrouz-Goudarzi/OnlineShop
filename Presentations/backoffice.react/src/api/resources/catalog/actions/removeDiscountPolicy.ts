import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/catalog/products/{id}/discount-policies/{policyId}. */
export function removeDiscountPolicy(id: string, policyId: string): Promise<void> {
  return del(`${endpoints.catalogCommands}/products/${id}/discount-policies/${policyId}`, { auth: true });
}
