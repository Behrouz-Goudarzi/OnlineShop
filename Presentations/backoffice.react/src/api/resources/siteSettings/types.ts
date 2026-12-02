/** Mirrors AdminSiteSettingsResponse — every field is returned and must be sent back on save. */
export interface SiteSettingsItem {
  id: string;
  siteName: string;
  siteDescription: string;
  logoUrl?: string | null;
  faviconUrl?: string | null;
  defaultTitle?: string | null;
  defaultMetaDescription?: string | null;
  defaultKeywords?: string | null;
  canonicalBaseUrl?: string | null;
  openGraphImageUrl?: string | null;
  twitterHandle?: string | null;
  instagramUrl?: string | null;
  telegramUrl?: string | null;
  supportPhone?: string | null;
  supportEmail?: string | null;
  address?: string | null;
  headScripts?: string | null;
  bodyStartScripts?: string | null;
  bodyEndScripts?: string | null;
  maintenanceMode: boolean;
  maintenanceMessage?: string | null;
  aboutTitle?: string | null;
  aboutSubtitle?: string | null;
  aboutHeroImageUrl?: string | null;
  aboutBody?: string | null;
  aboutHighlights?: string | null;
  contactPageTitle?: string | null;
  contactPageContent?: string | null;
  rulesPageTitle?: string | null;
  rulesPageContent?: string | null;
  heroEyebrow?: string | null;
  heroTitle?: string | null;
  heroSubtitle?: string | null;
  heroImageUrl?: string | null;
  trustBadgeEnabled: boolean;
  trustBadgeScriptUrl?: string | null;
}

export type SiteSettingsInput = Omit<SiteSettingsItem, 'id'>;
