import { put } from '../../../client';
import { endpoints } from '../../../config';
import type { SiteSettingsInput, SiteSettingsItem } from '../types';

/** PUT /api/admin/site-settings — AdminOnly on the API; BackOffice users get 403. */
export function updateSiteSettings(input: SiteSettingsInput): Promise<SiteSettingsItem> {
  return put<SiteSettingsItem>(endpoints.siteSettings, input, { auth: true });
}
