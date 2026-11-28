import { del } from '../../../client';
import { endpoints } from '../../../config';

/** DELETE /api/addresses/{id} — removing an address promotes the next one to default. */
export function deleteAddress(id: string): Promise<void> {
  return del<void>(`${endpoints.addresses}/${id}`, { auth: true });
}
