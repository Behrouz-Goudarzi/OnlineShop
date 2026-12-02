import { post } from '../../../client';
import { endpoints } from '../../../config';

export interface ReminderResult { reminders: number }

export function remindAbandonedCart(id: string): Promise<ReminderResult> {
  return post<ReminderResult>(`${endpoints.abandonedCarts}/${id}/remind`, {}, { auth: true });
}
