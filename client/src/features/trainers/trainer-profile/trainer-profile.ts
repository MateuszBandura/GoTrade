import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map, switchMap } from 'rxjs';
import { AccountService } from '../../../core/services/account-service';
import { ListingService } from '../../../core/services/listing-service';
import { TrainerService } from '../../../core/services/trainer-service';
import { Team } from '../../../types/trainer';
import { ListingCard } from '../../listings/listing-card/listing-card';

// "29 listopada 2026" - Intl instead of DatePipe, like the listing card: no Angular locale data
// for Polish is registered. With a day the month comes out in the genitive, as Polish needs it
const memberSinceFormat = new Intl.DateTimeFormat('pl-PL', {
  day: 'numeric',
  month: 'long',
  year: 'numeric',
});

// Team colours from the game. Tailwind's palette, not DaisyUI's info / error / warning:
// these are identities, not states. Text colours picked for AA contrast on each background
const teamClasses: Record<Team, string> = {
  Mystic: 'bg-blue-600 text-white',
  Valor: 'bg-red-600 text-white',
  Instinct: 'bg-yellow-400 text-black',
};

// /trainers/:username - anyone's public profile and Active listings, no login needed
@Component({
  selector: 'app-trainer-profile',
  imports: [ListingCard, RouterLink],
  templateUrl: './trainer-profile.html',
  styleUrl: './trainer-profile.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TrainerProfile {
  private trainerService = inject(TrainerService);
  private listingService = inject(ListingService);
  private accountService = inject(AccountService);

  // The :username route parameter, bound by withComponentInputBinding (app.config.ts).
  // Going from one profile to another reuses this component: only the input changes,
  // and the resource below fetches again
  readonly username = input.required<string>();

  // One loading / error state for the page. The profile first, the listings only once the trainer
  // exists: an unknown one is a single 404 (errorInterceptor shows the not-found page, nothing
  // here handles it). Not forkJoin in parallel: /trainers/me would also call
  // /api/trainers/me/listings - the API's own "my listings" route, a 401 for a guest - and race
  // the profile's 404, sending a guest to the login page instead of not-found
  protected readonly trainer = rxResource({
    params: () => this.username(),
    stream: ({ params: username }) =>
      this.trainerService
        .getProfile(username)
        .pipe(
          switchMap((profile) =>
            this.listingService
              .getOfTrainer(username)
              .pipe(map((listings) => ({ profile, listings }))),
          ),
        ),
  });

  // value() throws in the error state; hasValue() guards it
  private readonly data = computed(() => (this.trainer.hasValue() ? this.trainer.value() : null));
  protected readonly profile = computed(() => this.data()?.profile ?? null);
  // The two sections, Have first. One list for the template's @for - the markup is the same
  protected readonly sections = computed(() => {
    const listings = this.data()?.listings ?? [];
    return [
      { id: 'have', heading: 'Oferuje', listings: listings.filter((l) => l.kind === 'Have') },
      { id: 'want', heading: 'Szuka', listings: listings.filter((l) => l.kind === 'Want') },
    ];
  });

  // Our own profile: a note that this is the public view (Paused listings aren't in it).
  // Both sides are the stored spelling, so a plain comparison is enough
  protected readonly isMe = computed(() => {
    const profile = this.profile();
    return !!profile && profile.username === this.accountService.currentUser()?.username;
  });

  protected readonly teamClass = computed(() => {
    const team = this.profile()?.team;
    return team ? teamClasses[team] : '';
  });

  protected readonly memberSinceLabel = computed(() => {
    const profile = this.profile();
    return profile ? memberSinceFormat.format(new Date(profile.memberSince)) : '';
  });
}
