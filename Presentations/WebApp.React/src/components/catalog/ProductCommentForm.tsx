import { useRef, useState, type FormEvent } from 'react';
import { errorMessage } from '../../api/errors';
import { addComment } from '../../api/resources/comments/actions/addComment';
import { Button } from '../ui/Button';

interface ProductCommentFormProps {
  productId: string;
  onSubmitted: () => void;
}

export function ProductCommentForm({ productId, onSubmitted }: ProductCommentFormProps) {
  const [text, setText] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const inFlight = useRef(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const content = text.trim();
    if (!content || inFlight.current) return;

    inFlight.current = true;
    setSubmitting(true);
    setError(null);
    try {
      await addComment(productId, content);
      setText('');
      onSubmitted();
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      inFlight.current = false;
      setSubmitting(false);
    }
  }

  return (
    <form className="comment-form" onSubmit={submit}>
      <label htmlFor="comment">نظر شما</label>
      <textarea id="comment" rows={3} value={text} onChange={(event) => setText(event.target.value)} />
      {error ? <p className="inline-error" role="alert">{error}</p> : null}
      <Button type="submit" loading={submitting} disabled={!text.trim()}>
        {submitting ? 'در حال ارسال…' : 'ثبت نظر'}
      </Button>
    </form>
  );
}
