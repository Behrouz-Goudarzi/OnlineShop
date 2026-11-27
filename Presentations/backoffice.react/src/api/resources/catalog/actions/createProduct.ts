import { post } from '../../../client';
import { endpoints } from '../../../config';
import type { CreateProductInput } from '../types';

export interface CreateProductResponse {
  productId: string;
  salesUnit: string;
}

/** POST /api/catalog/products. */
export function createProduct(input: CreateProductInput): Promise<CreateProductResponse> {
  return post<CreateProductResponse>(`${endpoints.catalogCommands}/products`, input, { auth: true });
}
