import { useId, type ReactNode } from 'react';

export interface TooltipProps {
  text: string;
  children: ReactNode;
}

/**
 * skill: popovers
 * Short hint on hover and on keyboard focus. The bubble is described-by the trigger
 * so assistive technology reads it too.
 */
export function Tooltip({ text, children }: TooltipProps) {
  const id = useId();
  return (
    <span className="ds-tooltip" aria-describedby={id}>
      {children}
      <span className="ds-tooltip__bubble" id={id} role="tooltip">
        {text}
      </span>
    </span>
  );
}
