import { Component, computed, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';

export type Tone = 'neutral' | 'good' | 'warn' | 'bad';

const TONES: Record<Tone, string> = {
  neutral: 'bg-surface-high text-ink',
  good: 'bg-good-soft text-good',
  warn: 'bg-warn-soft text-warn',
  bad: 'bg-bad-soft text-bad',
};

/** A short status. The icon and the text say the same as the colour. */
@Component({
  selector: 'app-badge',
  imports: [MatIcon],
  template: `
    <span [class]="classes()">
      <mat-icon class="size-4! text-base! leading-none!" aria-hidden="true">{{ icon() }}</mat-icon>
      <ng-content />
    </span>
  `,
})
export class Badge {
  readonly icon = input.required<string>();
  readonly tone = input<Tone>('neutral');
  protected readonly classes = computed(
    () =>
      `inline-flex items-center gap-1 rounded-full py-0.5 pr-2.5 pl-2 text-sm font-medium whitespace-nowrap ${TONES[this.tone()]}`,
  );
}
