import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AccountService } from '../services/account-service';

// Guests only (home, login, register). A logged-in user has nothing to do there
export const guestGuard: CanActivateFn = () => {
  const accountService = inject(AccountService);
  const router = inject(Router);

  if (!accountService.currentUser()) return true;

  return router.createUrlTree(['/listings']);
};
