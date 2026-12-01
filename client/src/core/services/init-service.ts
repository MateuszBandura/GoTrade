import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AccountService } from './account-service';

@Injectable({
  providedIn: 'root',
})
export class InitService {
  private accountService = inject(AccountService);

  // The access token is only in memory, so after a reload we start knowing nothing.
  // The HttpOnly cookie survives the reload: one refresh tells us who we are.
  // Returns a Promise - provideAppInitializer waits for it, so guards run only once we know.
  init(): Promise<void> {
    return firstValueFrom(this.accountService.refresh()).then(
      () => undefined,
      // No cookie, expired or revoked: a normal guest, not an error
      () => undefined,
    );
  }
}
