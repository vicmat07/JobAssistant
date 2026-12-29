import { effect, untracked } from '@angular/core';

/** Reloads the resource regularly for as long as the condition holds and the component exists. */
export function reloadWhile(
  resource: { reload(): boolean },
  condition: () => boolean,
  milliseconds: number,
): void {
  effect((onCleanup) => {
    if (!condition()) return;

    const timer = setInterval(() => untracked(() => resource.reload()), milliseconds);
    onCleanup(() => clearInterval(timer));
  });
}
