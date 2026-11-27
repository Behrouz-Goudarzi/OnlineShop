import { describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ToastProvider } from '../../components/ui/ToastProvider';
import { listZoneMethodIds } from '../../api/resources/shipping/actions/listZoneMethodIds';
import { setZoneMethods } from '../../api/resources/shipping/actions/setZoneMethods';
import { MatrixPanel } from './MatrixPanel';

vi.mock('../../api/resources/shipping/actions/listZoneMethodIds', () => ({ listZoneMethodIds: vi.fn() }));
vi.mock('../../api/resources/shipping/actions/setZoneMethods', () => ({ setZoneMethods: vi.fn() }));

const zones = [{ id: 'z1', name: 'تهران', code: 'THR', province: 'تهران', city: 'تهران', active: true }];
const methods = [
  { id: 'm1', name: 'پیک تهران', code: 'COURIER', description: null, deliveryType: 1, baseFee: 50000, freeOverAmount: null, estimatedDays: 1, active: true, sortOrder: 0 },
  { id: 'm2', name: 'پست پیشتاز', code: 'POST', description: null, deliveryType: 2, baseFee: 30000, freeOverAmount: null, estimatedDays: 3, active: true, sortOrder: 1 }
];

describe('MatrixPanel', () => {
  it('saves exactly the selected method ids and shows the server message on failure', async () => {
    const user = userEvent.setup();
    vi.mocked(listZoneMethodIds).mockResolvedValue(['m1']);
    vi.mocked(setZoneMethods).mockRejectedValue(new Error('منطقه پیدا نشد.'));

    render(
      <ToastProvider>
        <MatrixPanel zones={zones} methods={methods} />
      </ToastProvider>
    );

    const postCheckbox = await screen.findByRole('checkbox', { name: /پست پیشتاز/ });
    expect(screen.getByRole('checkbox', { name: /پیک تهران/ })).toBeChecked();
    await user.click(postCheckbox);
    await user.click(screen.getByRole('button', { name: 'ذخیرهٔ ماتریس' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('منطقه پیدا نشد.');
    expect(setZoneMethods).toHaveBeenCalledWith('z1', ['m1', 'm2']);
  });
});
