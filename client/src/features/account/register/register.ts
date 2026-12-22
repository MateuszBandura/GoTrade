import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import {
  email,
  FieldTree,
  form,
  FormField,
  FormRoot,
  maxLength,
  minLength,
  pattern,
  required,
} from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { firstValueFrom } from 'rxjs';
import { AccountService } from '../../../core/services/account-service';
import { RegisterCreds } from '../../../types/user';

// One error from ASP.NET Identity (result.Errors in AccountController.Register)
type IdentityError = { code: string; description: string };

@Component({
  selector: 'app-register',
  imports: [FormField, FormRoot, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  private accountService = inject(AccountService);
  private router = inject(Router);
  private toastr = inject(ToastrService);

  protected creds = signal<RegisterCreds>({
    username: '',
    email: '',
    password: '',
    friendCode: '',
  });

  // Same rules as RegisterDto in the API - checked here for instant feedback,
  // the API checks again (the client can always be bypassed)
  protected registerForm = form(
    this.creds,
    (p) => {
      required(p.username, { message: 'Podaj nazwę trenera' });
      required(p.email, { message: 'Podaj email' });
      email(p.email, { message: 'To nie jest poprawny email' });
      required(p.password, { message: 'Podaj hasło' });
      minLength(p.password, 6, { message: 'Hasło musi mieć co najmniej 6 znaków' });
      maxLength(p.password, 50, { message: 'Hasło może mieć najwyżej 50 znaków' });
      required(p.friendCode, { message: 'Podaj kod przyjaciela' });
      pattern(p.friendCode, /^\d{12}$/, { message: 'Kod przyjaciela to 12 cyfr' });
    },
    {
      submission: {
        action: async (root) => {
          try {
            const user = await firstValueFrom(this.accountService.register(this.creds()));
            this.toastr.success(`Konto założone. Witaj, ${user.username}!`);
          } catch (error) {
            return serverErrors(error, root);
          }

          await this.router.navigateByUrl('/listings');
          return undefined;
        },
      },
    },
  );

  // Digits only, at most 12. The game shows the code as "1234 5678 9012", so a pasted code
  // has spaces - they are dropped BEFORE cutting to 12 (a native maxlength would cut first
  // and leave only 10 digits). That's why there is no maxLength rule in the schema.
  protected onFriendCodeInput(event: Event) {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 12);

    // Both: the element (so the letter disappears from the screen) and the model
    // (whichever of our handler and [formField]'s own listener runs first)
    input.value = digits;
    this.registerForm.friendCode().value.set(digits);
  }
}

// Identity errors get attached to the field they are about (fieldTree), so they show up under
// that input - "username taken" under the username, password rules under the password.
// Anything else lands on the whole form.
function serverErrors(error: unknown, root: FieldTree<RegisterCreds>) {
  if (!(error instanceof HttpErrorResponse)) {
    return { kind: 'server', message: 'Coś poszło nie tak, spróbuj ponownie' };
  }
  if (error.status === 0) return { kind: 'server', message: 'Brak połączenia z serwerem' };

  if (error.status === 400 && Array.isArray(error.error)) {
    return (error.error as IdentityError[]).map((e) => ({
      kind: 'server',
      message: e.description,
      fieldTree: e.code.includes('UserName')
        ? root.username
        : e.code.includes('Email')
          ? root.email
          : e.code.startsWith('Password')
            ? root.password
            : undefined,
    }));
  }

  return { kind: 'server', message: 'Coś poszło nie tak, spróbuj ponownie' };
}
