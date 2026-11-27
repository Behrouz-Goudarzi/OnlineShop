import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listProducts } from '../../api/resources/catalog/actions/listProducts';
import { createStory } from '../../api/resources/content/actions/createStory';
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
});
