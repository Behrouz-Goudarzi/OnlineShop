import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { AddDiscountPolicyInput } from '../types';

/** POST /api/catalog/products/{id}/discount-policies. */
export function addDiscountPolicy(id: string, input: AddDiscountPolicyInput): Promise<{ productId: string; policyId: string }> {
  return post(`${endpoints.catalogCommands}/products/${id}/discount-policies`, input, { auth: true });
}
