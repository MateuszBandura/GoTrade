import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AccountService } from '../services/account-service';

// Logged-in users only. A guest goes to login, and comes back here afterwards (returnUrl)
export const authGuard: CanActivateFn = (route, state) => {
  const accountService = inject(AccountService);
  const router = inject(Router);

  if (accountService.currentUser()) return true;

  return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};
