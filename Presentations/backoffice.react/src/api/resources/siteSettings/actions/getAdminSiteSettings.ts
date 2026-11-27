import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { SiteSettingsItem } from '../types';

/** GET /api/admin/site-settings — full settings document for the back office. */
export function getAdminSiteSettings(signal?: AbortSignal): Promise<SiteSettingsItem> {
  return get<SiteSettingsItem>(endpoints.siteSettings, { auth: true, signal });
}
