import { ActivatedRouteSnapshot, Routes } from '@angular/router';
import { authGuard } from '../core/guards/auth-guard';
import { guestGuard } from '../core/guards/guest-guard';
import { Login } from '../features/account/login/login';
import { Register } from '../features/account/register/register';
import { Home } from '../features/home/home';
import { ListingForm } from '../features/listings/listing-form/listing-form';
import { ListingsPage } from '../features/listings/listings-page/listings-page';
import { NotFound } from '../shared/errors/not-found/not-found';
import { ServerError } from '../shared/errors/server-error/server-error';

export const routes: Routes = [
  // Guests only - a logged-in user is sent to /listings
  { path: '', component: Home, canActivate: [guestGuard], title: 'GoTrade' },
  { path: 'login', component: Login, canActivate: [guestGuard], title: 'Logowanie - GoTrade' },
  {
    path: 'register',
    component: Register,
    canActivate: [guestGuard],
    title: 'Rejestracja - GoTrade',
  },

  // Everyone. A guest sees all listings; logged in, also "Moje ogłoszenia"
  { path: 'listings', component: ListingsPage, title: 'Ogłoszenia - GoTrade' },
  // Anyone's public profile. The title is a function of the route: the username from the URL.
  // Lazy (loadComponent): its code is a separate chunk, downloaded on the first visit -
  // the initial bundle stays under its 500 kB budget
  {
    path: 'trainers/:username',
    loadComponent: () =>
      import('../features/trainers/trainer-profile/trainer-profile').then((m) => m.TrainerProfile),
    title: (route: ActivatedRouteSnapshot) => `Trener ${route.params['username']} - GoTrade`,
  },

  // Logged-in pages. Still to come with their features: matches, trades, profile
  {
    path: 'listings/new',
    component: ListingForm,
    canActivate: [authGuard],
    title: 'Nowe ogłoszenie - GoTrade',
  },

  // Errors - errorInterceptor sends 404 / 500 from the API here
  { path: 'not-found', component: NotFound, title: 'Nie znaleziono - GoTrade' },
  { path: 'server-error', component: ServerError, title: 'Błąd serwera - GoTrade' },
  { path: '**', component: NotFound, title: 'Nie znaleziono - GoTrade' },
];
