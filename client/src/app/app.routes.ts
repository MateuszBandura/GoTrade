import { Routes } from '@angular/router';
import { guestGuard } from '../core/guards/guest-guard';
import { Login } from '../features/account/login/login';
import { Register } from '../features/account/register/register';
import { Explore } from '../features/explore/explore';
import { Home } from '../features/home/home';
import { NotFound } from '../shared/errors/not-found/not-found';
import { ServerError } from '../shared/errors/server-error/server-error';

export const routes: Routes = [
  // Guests only - a logged-in user is sent to /explore
  { path: '', component: Home, canActivate: [guestGuard], title: 'GoTrade' },
  { path: 'login', component: Login, canActivate: [guestGuard], title: 'Logowanie - GoTrade' },
  { path: 'register', component: Register, canActivate: [guestGuard], title: 'Rejestracja - GoTrade' },

  // Everyone
  { path: 'explore', component: Explore, title: 'Przeglądaj - GoTrade' },

  // Logged-in pages (authGuard) come with their features: matches, listings, trades, profile

  // Errors - errorInterceptor sends 404 / 500 from the API here
  { path: 'not-found', component: NotFound, title: 'Nie znaleziono - GoTrade' },
  { path: 'server-error', component: ServerError, title: 'Błąd serwera - GoTrade' },
  { path: '**', component: NotFound, title: 'Nie znaleziono - GoTrade' },
];
