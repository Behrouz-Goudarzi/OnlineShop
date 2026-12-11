import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { createStory } from '../../api/resources/content/actions/createStory';
import type { StoryItem } from '../../api/resources/content/types';
import { StoriesPanel } from './StoriesPanel';

vi.mock('../../api/resources/catalog/actions/listProducts', () => ({ listProducts: vi.fn() }));
vi.mock('../../api/resources/content/actions/createStory', () => ({ createStory: vi.fn() }));

describe('StoriesPanel', () => {
  it('rejects a slide without media before calling the API', async () => {
    const user = userEvent.setup();
    vi.mocked(listProducts).mockResolvedValue({ items: [], page: 1, pageSize: 30, totalCount: 0 });

    render(
      <ToastProvider>
        <StoriesPanel stories={[]} loading={false} error={null} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.click(screen.getByRole('button', { name: 'استوری تازه' }));
    await user.type(screen.getByLabelText('عنوان'), 'دستور پخت آش');
    await user.type(screen.getByLabelText('نشانی (slug)'), 'ash-recipe');
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ استوری' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('فریم ۱ نشانی رسانه ندارد.');
    expect(createStory).not.toHaveBeenCalled();
  });

  it('previews API-rooted cover, image, and video media URLs in the editor', async () => {
    const user = userEvent.setup();
    vi.mocked(listProducts).mockResolvedValue({ items: [], page: 1, pageSize: 30, totalCount: 0 });
    const story: StoryItem = {
      id: 'story-1', slug: 'recipe', title: 'Recipe', summary: '', coverImageUrl: '/Uploads/cover.png',
      musicUrl: null, status: 'Draft', statusTitle: 'پیش‌نویس', sortOrder: 0,
      slides: [
        { id: 'slide-image', kind: 'Image', mediaUrl: '/Uploads/slide.png', caption: 'Slide', durationSeconds: 5, sortOrder: 0 },
        { id: 'slide-video', kind: 'Video', mediaUrl: '/Uploads/clip.mp4', caption: 'Clip', durationSeconds: 5, sortOrder: 1 }
      ],
      productIds: []
    };

    render(
      <ToastProvider>
        <StoriesPanel stories={[story]} loading={false} error={null} onChanged={() => undefined} />
      </ToastProvider>
    );

    await user.click(screen.getByRole('button', { name: /ویرایش Recipe/ }));

    expect(screen.getByAltText('Cover preview')).toHaveAttribute('src', expect.stringContaining('/Uploads/cover.png'));
    expect(screen.getByAltText('Slide')).toHaveAttribute('src', expect.stringContaining('/Uploads/slide.png'));
    const videoPreview = document.querySelector('video');
    expect(videoPreview).not.toBeNull();
    expect(videoPreview).toHaveAttribute('src', expect.stringContaining('/Uploads/clip.mp4'));
  });
});
