import { put } from '../../../client';
import { endpoints } from '../../../config';

/** PUT /api/catalog/products/{id}/weight-quantity-policy. */
export function changeWeightQuantityPolicy(id: string, defaultWeightGrams: number, weightStepGrams: number): Promise<void> {
  return put(`${endpoints.catalogCommands}/products/${id}/weight-quantity-policy`, { defaultWeightGrams, weightStepGrams }, { auth: true });
}
