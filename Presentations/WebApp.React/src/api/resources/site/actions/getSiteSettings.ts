import { get } from '../../../client';
import { endpoints } from '../../../config';
import type { PublicSiteSettings } from '../../../types';

/** GET /api/site-settings — public branding, SEO defaults and contact details. */
export function getSiteSettings(signal?: AbortSignal): Promise<PublicSiteSettings> {
  return get<PublicSiteSettings>(endpoints.siteSettings, { signal });
}
