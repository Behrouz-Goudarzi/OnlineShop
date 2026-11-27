import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listCampaigns } from '../../api/resources/advertising/actions/listCampaigns';
import { getAdvertisingPolicy } from '../../api/resources/advertising/actions/getAdvertisingPolicy';
import { createCampaign } from '../../api/resources/advertising/actions/createCampaign';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { listPages } from '../../api/resources/content/actions/listPages';
import { AdvertisingPage } from './AdvertisingPage';

vi.mock('../../api/resources/advertising/actions/listCampaigns', () => ({ listCampaigns: vi.fn() }));
vi.mock('../../api/resources/advertising/actions/getAdvertisingPolicy', () => ({ getAdvertisingPolicy: vi.fn() }));
vi.mock('../../api/resources/advertising/actions/createCampaign', () => ({ createCampaign: vi.fn() }));
vi.mock('../../api/resources/advertising/actions/updateCampaign', () => ({ updateCampaign: vi.fn() }));
vi.mock('../../api/resources/advertising/actions/changeCampaignStatus', () => ({ changeCampaignStatus: vi.fn() }));
vi.mock('../../api/resources/advertising/actions/updateAdvertisingPolicy', () => ({ updateAdvertisingPolicy: vi.fn() }));
vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/content/actions/listPages', () => ({ listPages: vi.fn() }));

const policy = {
  enabled: true,
  requireDisclosure: true,
  maxAdsPerPlacement: 3,
  defaultDurationDays: 30,
  frequencyCapHours: 24
};

async function openEditor() {
  const user = userEvent.setup();
  vi.mocked(listCampaigns).mockResolvedValue([]);
  vi.mocked(getAdvertisingPolicy).mockResolvedValue(policy);
  vi.mocked(listProducts).mockResolvedValue({ items: [], page: 1, pageSize: 50, totalCount: 0 });
  vi.mocked(listPages).mockResolvedValue([]);

  render(
    <ToastProvider>
      <AdvertisingPage />
    </ToastProvider>
  );

  await user.click(await screen.findByRole('button', { name: 'کمپین تازه' }));
  return user;
}

describe('AdvertisingPage', () => {
  it('rejects a target URL that is not http or https', async () => {
    const user = await openEditor();

    await user.type(screen.getByLabelText('نام کمپین'), 'کمپین یلدا');
    await user.type(screen.getByLabelText('عنوان نمایشی'), 'تخفیف یلدا');
    await user.type(screen.getByLabelText('نشانی مقصد (http/https)'), 'javascript:alert(1)');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ کمپین' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('نشانی مقصد باید با http یا https شروع شود.');
    expect(createCampaign).not.toHaveBeenCalled();
  });

  it('switches the target selector with the placement', async () => {
    const user = await openEditor();

    expect(screen.queryByLabelText('محصول هدف')).toBeNull();
    expect(screen.queryByLabelText('صفحهٔ محتوای هدف')).toBeNull();

    await user.selectOptions(screen.getByLabelText('جایگاه'), '2');
    expect(screen.getByLabelText('محصول هدف')).toBeInTheDocument();

    await user.selectOptions(screen.getByLabelText('جایگاه'), '3');
    expect(screen.getByLabelText('صفحهٔ محتوای هدف')).toBeInTheDocument();
    expect(screen.queryByLabelText('محصول هدف')).toBeNull();
  });
});
