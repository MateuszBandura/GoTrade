import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AccountService } from '../../core/services/account-service';
import { icons } from '../../shared/icons';

type NavItem = {
  label: string;
  link: string;
  icon: string;
  // Page not built yet - shown, but not clickable
  soon?: boolean;
};

// Guests and logged-in users see different items; the same list feeds the desktop navbar
// and the mobile dock, so both always show the same thing
const guestItems: NavItem[] = [
  { label: 'Start', link: '/', icon: icons.home },
  { label: 'Przeglądaj', link: '/explore', icon: icons.magnifyingGlass },
  { label: 'Zaloguj', link: '/login', icon: icons.login },
];

const userItems: NavItem[] = [
  { label: 'Przeglądaj', link: '/explore', icon: icons.magnifyingGlass },
  { label: 'Dopasowania', link: '/matches', icon: icons.arrowsRightLeft, soon: true },
  { label: 'Ogłoszenia', link: '/listings', icon: icons.clipboardDocumentList, soon: true },
  { label: 'Wymiany', link: '/trades', icon: icons.chatBubbleLeftRight, soon: true },
  { label: 'Profil', link: '/profile', icon: icons.userCircle, soon: true },
];

@Component({
  selector: 'app-nav',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './nav.html',
  styleUrl: './nav.css',
})
export class Nav {
  protected accountService = inject(AccountService);
  private router = inject(Router);

  protected readonly icons = icons;

  protected items = computed(() => (this.accountService.currentUser() ? userItems : guestItems));

  logout() {
    this.accountService.logout().subscribe({
      // Navigate either way - AccountService already cleared the user
      complete: () => this.router.navigateByUrl('/'),
      error: () => this.router.navigateByUrl('/'),
    });
  }
}
