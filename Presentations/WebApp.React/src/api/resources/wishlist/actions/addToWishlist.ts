import { post } from '../../../client';
import { endpoints } from '../../../config';

/** POST /api/wishlist — saves a product and returns the new id list. */
export function addToWishlist(productId: string): Promise<string[]> {
  return post<string[]>(endpoints.wishlist, { productId }, { auth: true });
}
