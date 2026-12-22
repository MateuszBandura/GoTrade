import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { email, form, FormField, FormRoot, required } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { firstValueFrom } from 'rxjs';
import { AccountService } from '../../../core/services/account-service';
import { LoginCreds } from '../../../types/user';

@Component({
  selector: 'app-login',
  imports: [FormField, FormRoot, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  private accountService = inject(AccountService);
  private router = inject(Router);
  private toastr = inject(ToastrService);
  private route = inject(ActivatedRoute);

  // The data lives in this signal - the form is a layer over it, not a copy
  protected creds = signal<LoginCreds>({ email: '', password: '' });

  protected loginForm = form(
    this.creds,
    (p) => {
      required(p.email, { message: 'Podaj email' });
      email(p.email, { message: 'To nie jest poprawny email' });
      required(p.password, { message: 'Podaj hasło' });
    },
    {
      // [formRoot] in the template calls this on submit, but only when the form is valid.
      // An invalid form gets all fields marked as touched instead, so their errors show up
      submission: {
        action: async () => {
          try {
            const user = await firstValueFrom(this.accountService.login(this.creds()));
            this.toastr.success(`Witaj, ${user.username}!`);
          } catch (error) {
            // Returned errors land on the form: loginForm().errors() in the template
            return { kind: 'server', message: errorMessage(error) };
          }

          // Back to the page authGuard sent us away from, if any
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/listings';
          await this.router.navigateByUrl(returnUrl);
          return undefined;
        },
      },
    },
  );
}

function errorMessage(error: unknown) {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 401) return 'Nieprawidłowy email lub hasło';
    if (error.status === 0) return 'Brak połączenia z serwerem';
  }
  return 'Coś poszło nie tak, spróbuj ponownie';
}
