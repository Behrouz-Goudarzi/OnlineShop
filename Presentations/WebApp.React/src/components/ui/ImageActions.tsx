// skill: image-actions
// Save and compare over the product image: 48px targets, dense glass so they stay legible
// over any photo, aria-pressed mirroring the filled icon.
import { useState } from 'react';
import { errorMessage } from '../../api/errors';
import { Icon } from '../../icons/Icon';
import { cn } from '../../lib/cn';
import { useCompare } from '../../state/CompareProvider';
import { useWishlist } from '../../state/WishlistProvider';
import { useToast } from './ToastProvider';

interface ImageActionsProps {
  productId: string;
  productName: string;
}

const base =
  'glass-dense grid h-12 w-12 place-items-center rounded-full text-ink transition-transform duration-150 motion-reduce:transition-none active:scale-95 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary focus-visible:ring-offset-2 focus-visible:ring-offset-bg disabled:cursor-not-allowed disabled:opacity-55';

export function ImageActions({ productId, productName }: ImageActionsProps) {
  const wishlist = useWishlist();
  const compare = useCompare();
  const toast = useToast();
  const [busy, setBusy] = useState(false);

  const saved = wishlist.has(productId);
  const compared = compare.has(productId);

  async function toggleSaved() {
    setBusy(true);
    try {
      await wishlist.toggle(productId);
      toast.push('success', saved ? `${productName} از ذخیره‌ها حذف شد.` : `${productName} ذخیره شد.`);
    } catch (failure) {
      toast.push('error', errorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="flex flex-row gap-2">
      <button
        type="button"
        aria-pressed={saved}
        aria-label={saved ? `حذف ${productName} از ذخیره‌ها` : `ذخیره ${productName}`}
        disabled={busy}
        onClick={toggleSaved}
        className={cn(base, saved && 'text-primary')}
      >
        <Icon name="Save" className={saved ? 'fill-current' : undefined} />
      </button>
      <button
        type="button"
        aria-pressed={compared}
        aria-label={compared ? `حذف ${productName} از مقایسه` : `افزودن ${productName} به مقایسه`}
        onClick={() => {
          compare.toggle(productId);
          if (!compared && compare.ids.length >= 4) toast.push('info', 'برای مقایسه حداکثر چهار محصول نگه داشته می‌شود.');
        }}
        className={cn(base, compared && 'text-primary')}
      >
        <Icon name="Compare" />
      </button>
    </div>
  );
}
