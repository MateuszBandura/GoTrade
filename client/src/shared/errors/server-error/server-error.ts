import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

// Body of a 500 from the API (ApiException in ExceptionMiddleware)
type ApiError = {
  statusCode: number;
  message: string;
  details?: string;
};

@Component({
  selector: 'app-server-error',
  imports: [RouterLink],
  templateUrl: './server-error.html',
  styleUrl: './server-error.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ServerError {
  // errorInterceptor passes the error in the navigation state. It can only be read while that
  // navigation is running - i.e. right here, when the component is created.
  // After a page reload there is no state: the page then shows just the generic text
  protected error = inject(Router).currentNavigation()?.extras.state?.['error'] as
    | ApiError
    | undefined;
}
