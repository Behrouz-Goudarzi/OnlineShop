import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { getAdminSiteSettings } from '../../api/resources/siteSettings/actions/getAdminSiteSettings';
import { updateSiteSettings } from '../../api/resources/siteSettings/actions/updateSiteSettings';
import { SettingsPage } from './SettingsPage';

vi.mock('../../api/resources/siteSettings/actions/getAdminSiteSettings', () => ({ getAdminSiteSettings: vi.fn() }));
vi.mock('../../api/resources/siteSettings/actions/updateSiteSettings', () => ({ updateSiteSettings: vi.fn() }));
vi.mock('../../auth/AuthProvider', () => ({
  useAuth: () => ({ user: { id: 'u1', email: 'a@b.c', name: 'مدیر', displayName: 'مدیر', roles: ['Admin'] } })
}));

const settings = {
  id: 's1',
  siteName: 'هوبوتین',
  siteDescription: 'فروشگاه خواروبار',
  logoUrl: null,
  faviconUrl: null,
  defaultTitle: null,
  defaultMetaDescription: null,
  defaultKeywords: null,
  canonicalBaseUrl: null,
  openGraphImageUrl: null,
  twitterHandle: null,
  instagramUrl: null,
  telegramUrl: null,
  supportPhone: null,
  supportEmail: null,
  address: null,
  headScripts: null,
  bodyStartScripts: null,
  bodyEndScripts: null,
  maintenanceMode: false,
  maintenanceMessage: null,
  aboutTitle: null,
  aboutSubtitle: null,
  aboutHeroImageUrl: null,
  aboutBody: null,
  aboutHighlights: null,
  contactPageTitle: null,
  contactPageContent: null,
  rulesPageTitle: null,
  rulesPageContent: null,
  heroEyebrow: 'خرید روزانه',
  heroTitle: 'تازه و مطمئن',
  heroSubtitle: 'از فروشگاه محلی شما',
  heroImageUrl: 'https://cdn.example.test/hero.webp',
  trustBadgeEnabled: false,
  trustBadgeScriptUrl: null
};

describe('SettingsPage', () => {
  it('shows the server message when saving settings fails', async () => {
    const user = userEvent.setup();
    vi.mocked(getAdminSiteSettings).mockResolvedValue(settings);
    vi.mocked(updateSiteSettings).mockRejectedValue(new Error('دسترسی به این بخش برای حساب شما مجاز نیست.'));

    render(
      <ToastProvider>
        <SettingsPage />
      </ToastProvider>
    );

    await user.click(await screen.findByRole('button', { name: 'ذخیرهٔ تنظیمات' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('دسترسی به این بخش برای حساب شما مجاز نیست.');
    expect(updateSiteSettings).toHaveBeenCalledWith(expect.objectContaining({ siteName: 'هوبوتین' }));
  });

  it('loads, edits, and saves hero and trust fields with the existing settings payload', async () => {
    const user = userEvent.setup();
    vi.mocked(getAdminSiteSettings).mockResolvedValue(settings);
    vi.mocked(updateSiteSettings).mockImplementation(async (payload) => ({ ...settings, ...payload }));

    render(<ToastProvider><SettingsPage /></ToastProvider>);

    const heroTitle = await screen.findByLabelText('عنوان هیرو');
    expect(heroTitle).toHaveValue('تازه و مطمئن');
    await user.clear(heroTitle);
    await user.type(heroTitle, 'محصولات تازهٔ روز');
    await user.clear(screen.getByLabelText('نشانی تصویر هیرو'));
    await user.type(screen.getByLabelText('نشانی تصویر هیرو'), 'https://cdn.example.test/new-hero.webp');
    await user.click(screen.getByLabelText('نمایش نماد اعتماد در فروشگاه'));
    await user.type(screen.getByLabelText('نشانی اسکریپت نماد اعتماد'), 'https://badge.example.test/widget.js');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ تنظیمات' }));

    expect(updateSiteSettings).toHaveBeenCalledWith(expect.objectContaining({
      siteName: 'هوبوتین',
      aboutTitle: null,
      rulesPageContent: null,
      heroEyebrow: 'خرید روزانه',
      heroTitle: 'محصولات تازهٔ روز',
      heroSubtitle: 'از فروشگاه محلی شما',
      heroImageUrl: 'https://cdn.example.test/new-hero.webp',
      trustBadgeEnabled: true,
      trustBadgeScriptUrl: 'https://badge.example.test/widget.js'
    }));
  }, 15000);
});
