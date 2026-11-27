import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { ProductCommentItem } from '../types';

/** PUT /api/admin/comments/{id} — approve or reject a product comment. */
export function moderateComment(id: string, approved: boolean): Promise<ProductCommentItem> {
  return put<ProductCommentItem>(`${endpoints.comments}/${id}`, { approved }, { auth: true });
}
