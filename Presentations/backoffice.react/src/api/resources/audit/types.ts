export interface AuditEntryItem {
  id: string;
  occurredAt: string;
  actorId: string | null;
  actorName: string | null;
  action: string;
  entityType: string;
  entityId: string | null;
  before: string | null;
  after: string | null;
  ipAddress: string | null;
  statusCode: number;
}

export interface AuditPage {
  items: AuditEntryItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}
