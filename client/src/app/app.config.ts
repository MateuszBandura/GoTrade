import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding, withViewTransitions } from '@angular/router';
import { provideToastr } from 'ngx-toastr';

import { routes } from './app.routes';
import { errorInterceptor } from '../core/interceptors/error-interceptor';
import { jwtInterceptor } from '../core/interceptors/jwt-interceptor';
import { InitService } from '../core/services/init-service';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // View Transitions API: the browser cross-fades the old and the new page on every navigation.
    // Component input binding: a routed component gets route parameters as inputs
    // (/trainers/:username -> username = input.required<string>()), no ActivatedRoute needed
    provideRouter(routes, withViewTransitions(), withComponentInputBinding()),
    // Order matters: a request goes error -> jwt -> server, the response comes back the other way.
    // So errorInterceptor sees an error only AFTER jwtInterceptor has tried a token refresh -
    // a 401 reaching it means the session really is gone
    provideHttpClient(withInterceptors([errorInterceptor, jwtInterceptor])),
    // The app waits for this Promise before the first navigation, so guards already know the user
    provideAppInitializer(() => inject(InitService).init()),
    // Styled with DaisyUI instead of the library's toastr.css (see styles.css)
    provideToastr({
      positionClass: 'toast-gotrade',
      toastClass: 'alert shadow-lg cursor-pointer text-white',
      iconClasses: {
        success: 'alert-success',
        error: 'alert-error',
        info: 'alert-info',
        warning: 'alert-warning',
      },
      timeOut: 5000,
      preventDuplicates: true,
    }),
  ],
};
