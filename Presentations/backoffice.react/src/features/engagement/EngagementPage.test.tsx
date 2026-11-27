import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listComments } from '../../api/resources/engagement/actions/listComments';
import { listContactMessages } from '../../api/resources/engagement/actions/listContactMessages';
import { moderateComment } from '../../api/resources/engagement/actions/moderateComment';
import { EngagementPage } from './EngagementPage';

vi.mock('../../api/resources/engagement/actions/listComments', () => ({ listComments: vi.fn() }));
vi.mock('../../api/resources/engagement/actions/listContactMessages', () => ({ listContactMessages: vi.fn() }));
vi.mock('../../api/resources/engagement/actions/moderateComment', () => ({ moderateComment: vi.fn() }));
vi.mock('../../api/resources/engagement/actions/handleContactMessage', () => ({ handleContactMessage: vi.fn() }));

const comment = {
  id: 'c1',
  productId: 'p1',
  displayName: 'مریم',
  text: 'کیفیت خوب بود',
  createdAt: '2026-11-01T10:00:00+03:30',
  isApproved: false
};

describe('EngagementPage', () => {
  beforeEach(() => {
    vi.mocked(listComments).mockResolvedValue([comment]);
    vi.mocked(listContactMessages).mockResolvedValue([]);
    vi.spyOn(window, 'confirm').mockReturnValue(true);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows the server message when comment moderation fails', async () => {
    const user = userEvent.setup();
    vi.mocked(moderateComment).mockRejectedValue(new Error('نظر پیدا نشد.'));

    render(
      <ToastProvider>
        <EngagementPage />
      </ToastProvider>
    );

    await user.click(await screen.findByRole('button', { name: 'تأیید' }));

    await waitFor(() => expect(moderateComment).toHaveBeenCalledWith('c1', true));
    expect(await screen.findByText('نظر پیدا نشد.')).toBeInTheDocument();
  });
});
