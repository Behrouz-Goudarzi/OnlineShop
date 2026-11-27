// skill: progress-indicators (stepper)
// Named steps, aria-current on the current one, and text plus number so colour is never
// the only signal.
import { Icon } from '../../icons/Icon';

export function StepProgress({ steps, current }: { steps: string[]; current: number }) {
  return (
    <ol className="step-progress" aria-label="مراحل سفارش">
      {steps.map((step, index) => {
        const state = index < current ? 'done' : index === current ? 'current' : 'todo';
        return (
          <li
            key={step}
            className={`step-${state}`}
            aria-current={state === 'current' ? 'step' : undefined}
          >
            <span className="step-dot" aria-hidden="true">
              {state === 'done' ? <Icon name="Check" size={16} /> : index + 1}
            </span>
            <span className="step-label">{step}</span>
          </li>
        );
      })}
    </ol>
  );
}
