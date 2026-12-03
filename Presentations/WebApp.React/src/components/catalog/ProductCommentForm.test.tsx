import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const addComment = vi.hoisted(() => vi.fn());
vi.mock('../../api/resources/comments/actions/addComment', () => ({ addComment }));

import { ProductCommentForm } from './ProductCommentForm';

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((complete, fail) => { resolve = complete; reject = fail; });
  return { promise, resolve, reject };
}

describe('ProductCommentForm', () => {
  beforeEach(() => addComment.mockReset());
  afterEach(cleanup);

  it('submits one comment for overlapping submit events and refreshes the list once', async () => {
    const response = deferred<void>();
    const onSubmitted = vi.fn();
    addComment.mockReturnValue(response.promise);
    render(<ProductCommentForm productId="product-1" onSubmitted={onSubmitted} />);
    fireEvent.change(screen.getByLabelText('نظر شما'), { target: { value: 'توضیح محصول' } });
    const form = screen.getByLabelText('نظر شما').closest('form')!;

    fireEvent.submit(form);
    fireEvent.submit(form);

    expect(addComment).toHaveBeenCalledTimes(1);
    expect(addComment).toHaveBeenCalledWith('product-1', 'توضیح محصول');
    response.resolve();
    await screen.findByRole('button', { name: 'ثبت نظر' });
    expect(onSubmitted).toHaveBeenCalledTimes(1);
  });

  it('releases the local guard after a settled error so the customer may submit again', async () => {
    addComment.mockRejectedValueOnce(new Error('Try again.')).mockResolvedValueOnce(undefined);
    const onSubmitted = vi.fn();
    render(<ProductCommentForm productId="product-1" onSubmitted={onSubmitted} />);
    fireEvent.change(screen.getByLabelText('نظر شما'), { target: { value: 'توضیح محصول' } });
    const form = screen.getByLabelText('نظر شما').closest('form')!;

    fireEvent.submit(form);
    expect((await screen.findByRole('alert')).textContent).toContain('Try again.');
    fireEvent.submit(form);

    await screen.findByRole('button', { name: 'ثبت نظر' });
    expect(addComment).toHaveBeenCalledTimes(2);
    expect(onSubmitted).toHaveBeenCalledTimes(1);
  });

  it('does not let an old product response clear a new product comment draft', async () => {
    const response = deferred<void>();
    const submittedOldProduct = vi.fn();
    const submittedNewProduct = vi.fn();
    addComment.mockReturnValue(response.promise);
    function KeyedForm({ productId, onSubmitted }: { productId: string; onSubmitted: () => void }) {
      return <ProductCommentForm key={productId} productId={productId} onSubmitted={onSubmitted} />;
    }
    const view = render(<KeyedForm productId="product-old" onSubmitted={submittedOldProduct} />);
    fireEvent.change(screen.getByLabelText('نظر شما'), { target: { value: 'نظر قدیمی' } });
    fireEvent.submit(screen.getByLabelText('نظر شما').closest('form')!);

    view.rerender(<KeyedForm productId="product-new" onSubmitted={submittedNewProduct} />);
    const currentDraft = screen.getByLabelText('نظر شما') as HTMLTextAreaElement;
    fireEvent.change(currentDraft, { target: { value: 'پیش‌نویس محصول جدید' } });
    response.resolve();

    await waitFor(() => expect(submittedOldProduct).toHaveBeenCalledTimes(1));
    expect((screen.getByLabelText('نظر شما') as HTMLTextAreaElement).value).toBe('پیش‌نویس محصول جدید');
    expect(submittedNewProduct).not.toHaveBeenCalled();
  });
});
