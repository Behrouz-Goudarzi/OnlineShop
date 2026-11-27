import { postForm } from '../../../client';
import { endpoints } from '../../../config';
import type { UploadedImage } from '../../catalog/types';

/** POST /api/admin/uploads/images — multipart image upload. */
export function uploadImage(file: File): Promise<UploadedImage> {
  const data = new FormData();
  data.append('file', file, file.name);
  return postForm<UploadedImage>(`${endpoints.uploads}/images`, data, { auth: true });
}
