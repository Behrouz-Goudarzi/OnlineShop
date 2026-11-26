// skill: input-fields (one-time code) + glass-neumorphism
// One box per digit, auto-advance, paste fills the row, arrow keys and Backspace work,
// and the whole group is announced as a single field.
import { useRef, type ClipboardEvent, type KeyboardEvent } from 'react';

export interface OtpInputProps {
  value: string;
  onChange: (next: string) => void;
  length?: number;
  disabled?: boolean;
  error?: string | null;
}

export function OtpInput({ value, onChange, length = 6, disabled = false, error }: OtpInputProps) {
  const refs = useRef<Array<HTMLInputElement | null>>([]);
  const digits = Array.from({ length }, (_, index) => value[index] ?? '');

  const focusAt = (index: number) => {
    const target = refs.current[Math.max(0, Math.min(length - 1, index))];
    target?.focus();
    target?.select();
  };

  const handleChange = (index: number, raw: string) => {
    const clean = raw.replace(/\D/g, '');
    if (!clean) {
      onChange(value.slice(0, index));
      return;
    }
    // Digits are entered in order; a gap would shift every later digit.
    if (index > value.length) {
      focusAt(value.length);
      return;
    }
    const next = digits.slice();
    next[index] = clean[clean.length - 1] ?? '';
    onChange(next.join(''));
    focusAt(index + 1);
  };

  const handleKeyDown = (index: number, event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key === 'Backspace' && !digits[index]) {
      event.preventDefault();
      onChange(value.slice(0, Math.max(0, index - 1)));
      focusAt(index - 1);
      return;
    }
    if (event.key === 'ArrowLeft') {
      event.preventDefault();
      focusAt(index - 1);
    }
    if (event.key === 'ArrowRight') {
      event.preventDefault();
      focusAt(index + 1);
    }
  };

  const handlePaste = (event: ClipboardEvent<HTMLDivElement>) => {
    const pasted = event.clipboardData.getData('text').replace(/\D/g, '').slice(0, length);
    if (!pasted) return;
    event.preventDefault();
    onChange(pasted);
    focusAt(pasted.length);
  };

  return (
    <div
      className={`otp${error ? ' has-error' : ''}`}
      role="group"
      aria-label="کد یکبارمصرف"
      aria-invalid={error ? true : undefined}
      onPaste={handlePaste}
    >
      {digits.map((digit, index) => (
        <input
          key={index}
          ref={(node) => {
            refs.current[index] = node;
          }}
          value={digit}
          onChange={(event) => handleChange(index, event.target.value)}
          onKeyDown={(event) => handleKeyDown(index, event)}
          onFocus={(event) => event.target.select()}
          type="text"
          inputMode="numeric"
          pattern="[0-9]*"
          maxLength={1}
          autoComplete={index === 0 ? 'one-time-code' : 'off'}
          autoFocus={index === 0}
          aria-label={`رقم ${index + 1} از ${length}`}
          disabled={disabled}
        />
      ))}
    </div>
  );
}
