import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/wishlist/{productId} — removes a saved product and returns the new id list. */
export function removeFromWishlist(productId: string): Promise<string[]> {
  return del<string[]>(`${endpoints.wishlist}/${encodeURIComponent(productId)}`, { auth: true });
}
