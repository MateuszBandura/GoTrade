import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { finalize, Observable, shareReplay, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { LoginCreds, RegisterCreds, User } from '../../types/user';

@Injectable({
  providedIn: 'root',
})
export class AccountService {
  private http = inject(HttpClient);

  readonly accountUrl = environment.apiUrl + 'account/';

  // The access token lives ONLY here, in memory - never in localStorage, where any script
  // could read it. A page reload loses it; InitService gets a new one with refresh().
  readonly currentUser = signal<User | null>(null);

  // The refresh request currently on its way, shared by everyone who needs it (see refresh())
  private refreshInFlight: Observable<User> | null = null;

  // withCredentials on every account call: these are the requests that set or send
  // the HttpOnly refresh cookie, and cross-origin the browser only does that when asked to
  login(creds: LoginCreds) {
    return this.http
      .post<User>(this.accountUrl + 'login', creds, { withCredentials: true })
      .pipe(tap((user) => this.currentUser.set(user)));
  }

  register(creds: RegisterCreds) {
    return this.http
      .post<User>(this.accountUrl + 'register', creds, { withCredentials: true })
      .pipe(tap((user) => this.currentUser.set(user)));
  }

  // When several requests get a 401 at once, they must NOT each refresh: every refresh rotates
  // the token, so the second one would send an already used-up token. Instead the first call
  // starts the request and everyone else subscribes to that same one.
  refresh(): Observable<User> {
    this.refreshInFlight ??= this.http
      .post<User>(this.accountUrl + 'refresh', {}, { withCredentials: true })
      .pipe(
        tap({
          next: (user) => this.currentUser.set(user),
          // No valid session left - we are a guest now
          error: () => this.currentUser.set(null),
        }),
        // Done (either way) -> the next refresh is a new request
        finalize(() => (this.refreshInFlight = null)),
        // One HTTP request, its result handed to every subscriber
        shareReplay(1),
      );

    return this.refreshInFlight;
  }

  logout() {
    return (
      this.http
        .post<void>(this.accountUrl + 'logout', {}, { withCredentials: true })
        // Log out locally even if the request fails - the user asked for it
        .pipe(finalize(() => this.currentUser.set(null)))
    );
  }
}
