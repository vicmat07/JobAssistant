import { Component, computed, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { describeError } from './describe-error';

interface Loadable {
  hasValue(): boolean;
  isLoading(): boolean;
  error(): unknown;
  reload(): boolean;
}

/** Shows that something is loading for the first time, or why it could not be loaded. */
@Component({
  selector: 'app-load-state',
  imports: [MatButton, MatProgressBar],
  template: `
    @if (message(); as message) {
      <div
        class="flex flex-wrap items-center gap-4 rounded-xl bg-bad-soft p-4 text-bad"
        role="alert"
      >
        <p class="grow">{{ message }}</p>
        <button matButton="outlined" type="button" (click)="resource().reload()">Try again</button>
      </div>
    } @else if (resource().isLoading() && !resource().hasValue()) {
      <mat-progress-bar mode="indeterminate" aria-label="Loading" />
    }
  `,
})
export class LoadState {
  readonly resource = input.required<Loadable>();
  protected readonly message = computed(() => {
    const error = this.resource().error();
    return error ? describeError(error) : null;
  });
}
