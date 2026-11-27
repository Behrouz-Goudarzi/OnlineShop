import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { AuditPage } from '../types';

export interface ListAuditEntriesQuery {
  page?: number;
  pageSize?: number;
  entityType?: string;
  actorId?: string;
  from?: string;
  to?: string;
}

/** GET /api/admin/audit — newest first, paged server-side, Admin only. */
export function listAuditEntries(query: ListAuditEntriesQuery = {}, signal?: AbortSignal): Promise<AuditPage> {
  return get<AuditPage>(endpoints.audit, { auth: true, query: { ...query }, signal });
}
