import { downloadFile } from '../../../client';
import { endpoints } from '../../../config';

export function exportPrivacyCustomer(userId: string): Promise<Blob> {
  return downloadFile(`${endpoints.privacy}/${userId}/export`, 'application/json', { auth: true });
}
