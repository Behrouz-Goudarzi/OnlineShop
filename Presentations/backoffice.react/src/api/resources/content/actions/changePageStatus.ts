import { post } from '../../../client';
import { endpoints } from '../../../config';

export type PageStatusCommand = 'publish' | 'unpublish' | 'archive';

/** POST /api/admin/content/pages/{id}/{publish|unpublish|archive}. */
export function changePageStatus(id: string, command: PageStatusCommand): Promise<void> {
  return post<void>(`${endpoints.content}/pages/${id}/${command}`, undefined, { auth: true });
}
