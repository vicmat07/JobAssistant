import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AccountService, EXPECTS_UNAUTHORIZED } from './account.service';

/** Asks the user to log in again when the login has expired, and then returns to the same page. */
export const loginRequiredInterceptor: HttpInterceptorFn = (request, next) => {
  const router = inject(Router);
  const account = inject(AccountService);

  return next(request).pipe(
    catchError((error: unknown) => {
      const expired = error instanceof HttpErrorResponse && error.status === 401;
      if (expired && !request.context.get(EXPECTS_UNAUTHORIZED) && account.email()) {
        account.forget();
        void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }
      return throwError(() => error);
    }),
  );
};
