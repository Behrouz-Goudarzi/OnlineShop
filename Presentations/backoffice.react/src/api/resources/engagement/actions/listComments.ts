import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { ProductCommentItem } from '../types';

/** GET /api/admin/comments — newest first, approved and pending. */
export function listComments(signal?: AbortSignal): Promise<ProductCommentItem[]> {
  return get<ProductCommentItem[]>(endpoints.comments, { auth: true, signal });
}
