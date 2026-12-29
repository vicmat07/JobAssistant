import { HttpErrorResponse } from '@angular/common/http';

/** The problem details the API answers with. */
interface Problem {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Turns a failed request into something a person can act on. */
export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Something went wrong. Please try again.';
  if (error.status === 0 || error.status === 502 || error.status === 504)
    return 'The server cannot be reached. Check that the API is running.';
  if (error.status === 413) return 'The file is too large.';

  const problem = error.error as Problem | null;
  const messages = Object.values(problem?.errors ?? {}).flat();
  if (messages.length > 0) return [...new Set(messages)].join(' ');
  return problem?.detail ?? 'Something went wrong. Please try again.';
}
