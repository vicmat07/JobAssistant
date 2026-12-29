import { inject, signal } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { describeError } from './describe-error';

/** Runs requests that change something, one at a time, and tells the user how they ended. */
export function injectAction() {
  const snackBar = inject(MatSnackBar);
  const busy = signal(false);

  return {
    busy: busy.asReadonly(),
    /** Resolves to whether the work succeeded. */
    async run(work: () => Promise<unknown>, successMessage?: string): Promise<boolean> {
      if (busy()) return false;

      busy.set(true);
      try {
        await work();
        if (successMessage) snackBar.open(successMessage, undefined, { duration: 4000 });
        return true;
      } catch (error) {
        snackBar.open(describeError(error), 'Close', { duration: 12000 });
        return false;
      } finally {
        busy.set(false);
      }
    },
  };
}
