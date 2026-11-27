import { postForm } from '../../../client';
import { endpoints } from '../../../config';
import type { UploadedMedia } from '../../content/types';

/** POST /api/admin/uploads/media — story clips and background music, multipart. */
export function uploadMedia(file: File): Promise<UploadedMedia> {
  const data = new FormData();
  data.append('file', file, file.name);
  return postForm<UploadedMedia>(`${endpoints.uploads}/media`, data, { auth: true });
}
