import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { IsActiveMatchOptions, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { finalize } from 'rxjs';
import { AccountService } from '../../core/services/account-service';
import { icons } from '../../shared/icons';

type NavItem = {
  label: string;
  link: string;
  icon: string;
  // Page not built yet - shown, but not clickable
  soon?: boolean;
};

// When a nav item counts as the current page. "/" must match exactly - otherwise every URL
// starts with it. The others also own their sub-pages (/listings/new) and ignore the query
// (/listings?kind=have) - `exact: true` would compare both and switch the highlight off
const exactMatch: IsActiveMatchOptions = {
  paths: 'exact',
  queryParams: 'ignored',
  matrixParams: 'ignored',
  fragment: 'ignored',
};
const sectionMatch: IsActiveMatchOptions = { ...exactMatch, paths: 'subset' };

// Guests and logged-in users see different items; the same list feeds the desktop navbar
// and the mobile dock, so both always show the same thing
const guestItems: NavItem[] = [
  { label: 'Start', link: '/', icon: icons.home },
  { label: 'Ogłoszenia', link: '/listings', icon: icons.clipboardDocumentList },
  { label: 'Zaloguj', link: '/login', icon: icons.login },
];

const userItems: NavItem[] = [
  { label: 'Ogłoszenia', link: '/listings', icon: icons.clipboardDocumentList },
  { label: 'Dopasowania', link: '/matches', icon: icons.arrowsRightLeft, soon: true },
  { label: 'Wymiany', link: '/trades', icon: icons.chatBubbleLeftRight, soon: true },
  { label: 'Profil', link: '/profile', icon: icons.userCircle, soon: true },
];

@Component({
  selector: 'app-nav',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './nav.html',
  styleUrl: './nav.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Nav {
  protected accountService = inject(AccountService);
  private router = inject(Router);
  private toastr = inject(ToastrService);

  protected readonly icons = icons;

  protected activeOptions(link: string): IsActiveMatchOptions {
    return link === '/' ? exactMatch : sectionMatch;
  }

  protected items = computed(() => (this.accountService.currentUser() ? userItems : guestItems));

  logout() {
    // finalize: either way - AccountService already cleared the user, even if the request failed
    this.accountService
      .logout()
      .pipe(finalize(() => this.afterLogout()))
      .subscribe({ error: () => {} }); // the user is logged out locally - nothing to report
  }

  private afterLogout() {
    this.toastr.info('Wylogowano');
    this.router.navigateByUrl('/');
  }
}
