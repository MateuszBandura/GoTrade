import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { icons } from '../../../shared/icons';
import { PokemonSprite } from '../../../shared/pokemon-sprite/pokemon-sprite';
import { EditableListingStatus, Listing } from '../../../types/listing';

// "22 gru" this year, "22 gru 2025" before - Intl instead of DatePipe: the app has no Angular
// locale data for Polish registered, and the browser already knows how to format a Polish date.
// Created once, reused by every card
const thisYearFormat = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' });
const olderFormat = new Intl.DateTimeFormat('pl-PL', {
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

// One listing. The same card in "Moje ogłoszenia" (mine = true) and in the public list
@Component({
  selector: 'app-listing-card',
  imports: [PokemonSprite, RouterLink],
  templateUrl: './listing-card.html',
  styleUrl: './listing-card.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListingCard {
  readonly listing = input.required<Listing>();
  // Our own listing: "Mam / Szukam" instead of "Oferuje / Szuka", no author line,
  // and the Pause / Resume and Remove buttons
  readonly mine = input(false);
  // A request for this card is in flight: the buttons ignore clicks until it's done
  readonly busy = input(false);
  // The author line with a link to their profile. Off on the profile page itself,
  // where every card is the same trainer's
  readonly showAuthor = input(true);

  // The card only asks - the page calls the API and updates the list. With the status to set
  readonly statusChange = output<EditableListingStatus>();
  // The page asks for confirmation first
  readonly removeRequest = output<void>();

  protected readonly icons = icons;

  protected readonly isWant = computed(() => this.listing().kind === 'Want');
  protected readonly isPaused = computed(() => this.listing().status === 'Paused');

  // aria-disabled, not disabled: a disabled button drops the focus (to <body>) the moment it's
  // clicked, and a keyboard user would have to Tab back from the top of the page
  protected toggleStatus() {
    if (this.busy()) return;
    this.statusChange.emit(this.isPaused() ? 'Active' : 'Paused');
  }

  protected askRemove() {
    if (this.busy()) return;
    this.removeRequest.emit();
  }

  protected readonly kindLabel = computed(() => {
    if (this.mine()) return this.isWant() ? 'Szukam' : 'Mam';
    return this.isWant() ? 'Szuka' : 'Oferuje';
  });

  // What the listing actually says, as short labels.
  // true is always worth showing. false only on a Want: there it's a wish ("not shiny, please");
  // on a Have it's just the plain Pokemon. null (Want only) = don't care -> nothing to show
  protected readonly attributes = computed(() => {
    const l = this.listing();
    const want = this.isWant();
    const labels: string[] = [];

    if (l.isShiny) labels.push('Shiny');
    else if (want && l.isShiny === false) labels.push('Bez shiny');

    // A Have in a costume always names it; a Want may accept any costume
    if (l.hasCostume) labels.push(l.costumeName ?? 'Dowolny kostium');
    else if (want && l.hasCostume === false) labels.push('Bez kostiumu');

    if (l.maxType === 'Dynamax' || l.maxType === 'Gigantamax') labels.push(l.maxType);
    else if (want && l.maxType === 'None') labels.push('Bez Dynamax');

    if (l.hasBackground) labels.push('Tło');
    else if (want && l.hasBackground === false) labels.push('Bez tła');

    return labels;
  });

  protected readonly createdLabel = computed(() => {
    const created = new Date(this.listing().createdAt);
    const sameYear = created.getFullYear() === new Date().getFullYear();
    return (sameYear ? thisYearFormat : olderFormat).format(created);
  });
}
