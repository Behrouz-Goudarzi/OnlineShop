import { useEffect, useId, useRef, useState, type KeyboardEvent } from 'react';
import { Check, ChevronDown } from 'lucide-react';

export interface DropdownOption {
  value: string;
  label: string;
  description?: string;
}

export interface DropdownProps {
  label: string;
  options: DropdownOption[];
  value: string | null;
  onChange: (value: string) => void;
  placeholder?: string;
  hint?: string;
  error?: string | null;
  disabled?: boolean;
  required?: boolean;
}

/**
 * skill: popovers
 * A glass listbox. The trigger keeps focus for the whole interaction, so a keyboard user
 * never loses their place: arrows move `aria-activedescendant`, Enter selects, Escape
 * closes without a change. A pointer click outside also closes it.
 */
export function Dropdown({
  label,
  options,
  value,
  onChange,
  placeholder = 'انتخاب کنید',
  hint,
  error,
  disabled,
  required
}: DropdownProps) {
  const baseId = useId();
  const [open, setOpen] = useState(false);
  const selectedIndex = options.findIndex((option) => option.value === value);
  const [active, setActive] = useState(selectedIndex >= 0 ? selectedIndex : 0);
  const wrapRef = useRef<HTMLDivElement>(null);

  const selected = selectedIndex >= 0 ? options[selectedIndex] : null;

  useEffect(() => {
    if (!open) return;
    const onPointerDown = (event: MouseEvent) => {
      if (!wrapRef.current?.contains(event.target as Node)) setOpen(false);
    };
    document.addEventListener('mousedown', onPointerDown);
    return () => document.removeEventListener('mousedown', onPointerDown);
  }, [open]);

  const openMenu = () => {
    setActive(selectedIndex >= 0 ? selectedIndex : 0);
    setOpen(true);
  };

  const commit = (index: number) => {
    const option = options[index];
    if (!option) return;
    onChange(option.value);
    setOpen(false);
  };

  const onKeyDown = (event: KeyboardEvent<HTMLButtonElement>) => {
    if (disabled) return;
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      if (!open) {
        openMenu();
        return;
      }
      const delta = event.key === 'ArrowDown' ? 1 : -1;
      setActive((current) => (current + delta + options.length) % options.length);
    } else if (event.key === 'Home' && open) {
      event.preventDefault();
      setActive(0);
    } else if (event.key === 'End' && open) {
      event.preventDefault();
      setActive(options.length - 1);
    } else if ((event.key === 'Enter' || event.key === ' ') && open) {
      event.preventDefault();
      commit(active);
    } else if (event.key === 'Escape' && open) {
      event.preventDefault();
      setOpen(false);
    } else if (event.key === 'Tab' && open) {
      setOpen(false);
    }
  };

  const hintId = hint ? `${baseId}-hint` : undefined;
  const errorId = error ? `${baseId}-error` : undefined;

  return (
    <div className="ds-field" ref={wrapRef}>
      <span className="ds-label" id={`${baseId}-label`}>
        {label}
        {required && <span className="ds-label__required" aria-hidden="true">*</span>}
      </span>
      <div className="ds-dropdown">
        <button
          type="button"
          className="ds-dropdown__trigger"
          aria-haspopup="listbox"
          aria-expanded={open}
          aria-labelledby={`${baseId}-label`}
          aria-controls={open ? `${baseId}-list` : undefined}
          aria-activedescendant={open ? `${baseId}-option-${active}` : undefined}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? errorId : hint ? hintId : undefined}
          disabled={disabled}
          onClick={() => (open ? setOpen(false) : openMenu())}
          onKeyDown={onKeyDown}
        >
          <span className={selected ? undefined : 'ds-dropdown__placeholder'}>
            {selected ? selected.label : placeholder}
          </span>
          <ChevronDown className="ds-dropdown__chevron" size={18} aria-hidden="true" />
        </button>

        {open && (
          <ul className="ds-dropdown__menu" role="listbox" id={`${baseId}-list`} aria-labelledby={`${baseId}-label`}>
            {options.length === 0 && <li className="ds-cmdk__empty">گزینه‌ای نیست.</li>}
            {options.map((option, index) => (
              <li
                key={option.value}
                id={`${baseId}-option-${index}`}
                role="option"
                aria-selected={option.value === value}
                data-active={index === active}
                className="ds-dropdown__item"
                onMouseEnter={() => setActive(index)}
                onMouseDown={(event) => event.preventDefault()}
                onClick={() => commit(index)}
              >
                <span style={{ flex: 1 }}>
                  {option.label}
                  {option.description && <><br /><small>{option.description}</small></>}
                </span>
                {option.value === value && <Check size={16} aria-hidden="true" />}
              </li>
            ))}
          </ul>
        )}
      </div>
      {error ? (
        <p className="ds-error" id={errorId} role="alert">{error}</p>
      ) : hint ? (
        <p className="ds-hint" id={hintId}>{hint}</p>
      ) : null}
    </div>
  );
}
