import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import { sendContactMessage } from '../api/resources/contact/actions/sendContactMessage';
import { getPlacement } from '../api/resources/content/actions/getPlacement';
import { SiteProvider } from '../state/SiteProvider';
import { ContactPage } from './ContactPage';

vi.mock('../api/resources/contact/actions/sendContactMessage', () => ({ sendContactMessage: vi.fn() }));
vi.mock('../api/resources/content/actions/getPlacement', () => ({ getPlacement: vi.fn() }));
vi.mock('../api/resources/site/actions/getSiteSettings', () => ({ getSiteSettings: vi.fn().mockResolvedValue(null) }));
vi.mock('../components/ui/Seo', () => ({ Seo: () => null }));

const sendContactMessageMock = vi.mocked(sendContactMessage);
const getPlacementMock = vi.mocked(getPlacement);

describe('ContactPage message retry', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('preserves the message after a failed send and resends the same text through the form', async () => {
    getPlacementMock.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 24 });
    sendContactMessageMock.mockRejectedValueOnce(new Error('temporary contact failure'))
      .mockResolvedValueOnce({ id: 'local-receipt', createdAt: '2026-12-08T00:00:00Z' });
    render(<MemoryRouter><SiteProvider><ContactPage /></SiteProvider></MemoryRouter>);

    fireEvent.change(screen.getByLabelText('نام و نام خانوادگی'), { target: { value: 'Fixture Name' } });
    fireEvent.change(screen.getByLabelText('شمارهٔ تماس'), { target: { value: '09120000000' } });
    const message = 'Distinctive fixture message for retry';
    const messageField = screen.getByLabelText('متن پیام');
    fireEvent.change(messageField, { target: { value: message } });
    fireEvent.click(screen.getByRole('button', { name: 'ارسال پیام' }));

    const error = await screen.findByRole('alert');
    expect(within(error).getByText('temporary contact failure')).toBeTruthy();
    expect((messageField as HTMLTextAreaElement).value).toBe(message);
    expect(sendContactMessageMock).toHaveBeenCalledTimes(1);
    expect(sendContactMessageMock).toHaveBeenNthCalledWith(1, {
      name: 'Fixture Name',
      phone: '09120000000',
      text: message
    });

    fireEvent.click(screen.getByRole('button', { name: 'ارسال پیام' }));
    await waitFor(() => expect(sendContactMessageMock).toHaveBeenCalledTimes(2));
    expect(sendContactMessageMock).toHaveBeenNthCalledWith(2, {
      name: 'Fixture Name',
      phone: '09120000000',
      text: message
    });
  });

  it('announces a successful submission only after the request resolves', async () => {
    getPlacementMock.mockResolvedValue({ items: [], totalCount: 0, page: 1, pageSize: 24 });
    let resolveSend!: (receipt: { id: string; createdAt: string }) => void;
    const pendingSend = new Promise<{ id: string; createdAt: string }>((resolve) => {
      resolveSend = resolve;
    });
    sendContactMessageMock.mockReturnValue(pendingSend);
    render(<MemoryRouter><SiteProvider><ContactPage /></SiteProvider></MemoryRouter>);

    fireEvent.change(screen.getByLabelText('نام و نام خانوادگی'), { target: { value: 'Fixture Name' } });
    fireEvent.change(screen.getByLabelText('شمارهٔ تماس'), { target: { value: '09120000000' } });
    fireEvent.change(screen.getByLabelText('متن پیام'), { target: { value: 'Distinctive successful fixture message' } });
    fireEvent.click(screen.getByRole('button', { name: 'ارسال پیام' }));

    await waitFor(() => expect(sendContactMessageMock).toHaveBeenCalledTimes(1));
    expect(screen.queryByRole('status')).toBeNull();
    expect(screen.queryByText('پیام شما ثبت شد. در اولین فرصت کاری پاسخ می‌دهیم.')).toBeNull();

    resolveSend({ id: 'local-success-receipt', createdAt: '2026-12-08T00:00:00Z' });

    const status = await screen.findByRole('status');
    expect(within(status).getByText('پیام شما ثبت شد. در اولین فرصت کاری پاسخ می‌دهیم.')).toBeTruthy();
  });

  it('keeps the contact form usable after its auxiliary placement request fails', async () => {
    let rejectPlacement!: (failure: Error) => void;
    const failedPlacement = new Promise<never>((_resolve, reject) => {
      rejectPlacement = reject;
    });
    getPlacementMock.mockReturnValue(failedPlacement);
    sendContactMessageMock.mockResolvedValue({ id: 'local-contact-receipt', createdAt: '2026-12-08T00:00:00Z' });
    render(<MemoryRouter><SiteProvider><ContactPage /></SiteProvider></MemoryRouter>);

    await waitFor(() => expect(getPlacementMock).toHaveBeenCalledWith('Contact', undefined, expect.any(AbortSignal)));
    await act(async () => {
      rejectPlacement(new Error('temporary placement failure'));
      await failedPlacement.catch(() => undefined);
    });

    expect(screen.getByRole('heading', { name: 'پیام بفرستید' })).toBeTruthy();
    fireEvent.change(screen.getByLabelText('نام و نام خانوادگی'), { target: { value: 'Fixture Name' } });
    fireEvent.change(screen.getByLabelText('شمارهٔ تماس'), { target: { value: '09120000000' } });
    const message = 'Message after auxiliary placement failure';
    fireEvent.change(screen.getByLabelText('متن پیام'), { target: { value: message } });
    fireEvent.click(screen.getByRole('button', { name: 'ارسال پیام' }));

    await waitFor(() => expect(sendContactMessageMock).toHaveBeenCalledTimes(1));
    expect(sendContactMessageMock).toHaveBeenCalledWith({ name: 'Fixture Name', phone: '09120000000', text: message });
    expect(await screen.findByRole('status')).toBeTruthy();
    expect(screen.getByText('پیام شما ثبت شد. در اولین فرصت کاری پاسخ می‌دهیم.')).toBeTruthy();
  });
});
