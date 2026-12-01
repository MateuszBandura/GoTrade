import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AccountService } from '../services/account-service';

// Adds the access token to every API request. When the API answers 401 (token expired after
// 15 minutes), gets a new token with refresh() and sends the request once more.
export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const accountService = inject(AccountService);

  // Account endpoints prove identity with the password or the cookie, not the token.
  // Above all: a 401 from refresh itself must never trigger another refresh - endless loop
  if (req.url.startsWith(accountService.accountUrl)) return next(req);

  return next(withToken(req, accountService.currentUser()?.token)).pipe(
    catchError((error: unknown) => {
      // Only an expired / invalid token can be fixed by refreshing.
      // No user = a guest hit a protected endpoint - nothing to refresh
      const isExpiredToken =
        error instanceof HttpErrorResponse && error.status === 401 && accountService.currentUser();
      if (!isExpiredToken) return throwError(() => error);

      return accountService.refresh().pipe(
        // Refresh failed: the session is gone. The caller gets the ORIGINAL 401, not the
        // refresh error. This catchError sits BEFORE switchMap on purpose - errors of the
        // retried request below must reach the caller unchanged
        catchError(() => throwError(() => error)),
        // `next` goes to the next handler, not back into this interceptor,
        // so the retry happens once and can't loop
        switchMap((user) => next(withToken(req, user.token))),
      );
    }),
  );
};

function withToken(req: HttpRequest<unknown>, token: string | undefined) {
  return token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
}
