import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { catchError, throwError } from 'rxjs';
import { AccountService } from '../services/account-service';

// One place that reacts to API errors, so components don't each repeat it.
// The error is always passed on afterwards - the caller can still handle it its own way.
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toastr = inject(ToastrService);
  const router = inject(Router);
  const accountService = inject(AccountService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) return throwError(() => error);

      // Account endpoints handle errors themselves: login / register show them in the form,
      // and a 401 from refresh at startup simply means "guest" - no toast for that
      if (req.url.startsWith(accountService.accountUrl)) return throwError(() => error);

      switch (error.status) {
        case 0:
          toastr.error('Brak połączenia z serwerem');
          break;
        case 400:
          // Validation errors - the form that sent the request shows them next to its fields
          break;
        case 401:
          // jwtInterceptor already tried a refresh and it failed: the session is over
          toastr.warning('Zaloguj się, aby kontynuować');
          router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
          break;
        case 403:
          toastr.error('Nie masz do tego dostępu');
          break;
        case 404:
          // Only a GET means "the page you opened doesn't exist". A 404 on PATCH / DELETE means
          // the thing acted on is gone (e.g. removed in another tab) - the caller says so and
          // refreshes; sending the user away from the page they're on would be wrong
          if (req.method !== 'GET') break;
          // skipLocationChange: the address bar keeps the URL the user asked for
          router.navigateByUrl('/not-found', { skipLocationChange: true });
          break;
        case 500:
          // The page shows the API's message (and, in Development, the stack trace)
          router.navigateByUrl('/server-error', { state: { error: error.error } });
          break;
        default:
          toastr.error('Coś poszło nie tak, spróbuj ponownie');
      }

      return throwError(() => error);
    }),
  );
};
