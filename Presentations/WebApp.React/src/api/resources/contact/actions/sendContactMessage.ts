import { post } from '../../../client';

export interface ContactMessageInput {
  name: string;
  phone?: string;
  email?: string;
  subject?: string;
  text: string;
}

export interface ContactMessageReceipt {
  id: string;
  createdAt: string;
}

/** POST /api/contact/messages — the contact page sends one message to the support inbox. */
export function sendContactMessage(input: ContactMessageInput, signal?: AbortSignal): Promise<ContactMessageReceipt> {
  return post<ContactMessageReceipt>('api/contact/messages', input, { signal });
}
