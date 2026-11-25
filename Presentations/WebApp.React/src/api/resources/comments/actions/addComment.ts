import { post } from '../../../client';
import type { ProductComment } from '../../../types';

/** POST /api/products/{productId}/comments — submits a comment for moderation. */
export function addComment(productId: string, text: string): Promise<ProductComment> {
  return post<ProductComment>(`api/products/${encodeURIComponent(productId)}/comments`, { text }, { auth: true });
}
