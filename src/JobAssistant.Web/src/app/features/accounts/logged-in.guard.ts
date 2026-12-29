import { inject } from '@angular/core';
import { CanActivateFn, RedirectCommand, Router } from '@angular/router';
import { AccountService } from './account.service';

export const loggedInGuard: CanActivateFn = async (_, state) => {
  const account = inject(AccountService);
  const router = inject(Router);
  const toLogin = () =>
    new RedirectCommand(
      router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } }),
    );

  try {
    return (await account.isLoggedIn()) || toLogin();
  } catch {
    // The API cannot be reached. The login page can say so; a blank page cannot.
    return toLogin();
  }
};
