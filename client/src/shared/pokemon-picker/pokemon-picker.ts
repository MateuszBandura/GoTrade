import {
  afterRenderEffect,
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  linkedSignal,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { PokemonService } from '../../core/services/pokemon-service';
import { Pokemon } from '../../types/pokemon';
import { icons } from '../icons';
import { PokemonSprite } from '../pokemon-sprite/pokemon-sprite';

// How many results are rendered at once - 1.2k buttons with images would be a heavy page
const PAGE_SIZE = 48;

// Search box + result grid over the whole catalog. Knows nothing about where it's used:
// it only reports the choice (Explore today, the "add listing" form later).
@Component({
  selector: 'app-pokemon-picker',
  imports: [FormField, PokemonSprite],
  templateUrl: './pokemon-picker.html',
  styleUrl: './pokemon-picker.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // A flex column: inside a parent with a fixed height (PickerDialog) the search stays on top and
  // only the results scroll; without one (Explore) it simply grows with its content
  host: { class: 'flex min-h-0 flex-col gap-4' },
})
export class PokemonPicker {
  private pokemonService = inject(PokemonService);

  // The parent owns the selection; the picker only highlights it
  readonly selectedId = input<number | null>(null);
  readonly selected = output<Pokemon>();
  // In a dialog: showModal() focuses the element with autofocus, so the user can type straight away.
  // Off by default - on a normal page autofocus would steal the focus on load
  readonly autofocusSearch = input(false);

  protected readonly icons = icons;
  protected readonly status = this.pokemonService.status;

  private readonly search = signal({ query: '' });
  protected readonly searchForm = form(this.search);

  // Names normalised once per catalog, not on every keystroke
  private readonly index = computed(() =>
    this.pokemonService.catalog().map((pokemon) => ({ pokemon, key: normalize(pokemon.name) })),
  );

  private readonly matches = computed(() => {
    const query = normalize(this.search().query).replace(/^#/, '');
    if (!query) return this.pokemonService.catalog();

    // Digits only = a dex number: "52" -> every Meowth form
    if (/^\d+$/.test(query)) {
      const dex = Number(query);
      return this.pokemonService.catalog().filter((p) => p.dexNumber === dex);
    }

    // Every word must appear somewhere, in any order: "alola meowth" finds "Meowth (Alola)"
    const words = query.split(' ');
    return this.index()
      .filter((entry) => words.every((word) => entry.key.includes(word)))
      .map((entry) => entry.pokemon);
  });

  // Back to one page whenever the results change (new query), but "show more" can raise it
  private readonly limit = linkedSignal({ source: this.matches, computation: () => PAGE_SIZE });

  protected readonly visible = computed(() => this.matches().slice(0, this.limit()));

  protected readonly hasMore = computed(() => this.visible().length < this.matches().length);

  protected readonly summary = computed(() => {
    const total = this.matches().length;
    return this.hasMore()
      ? `Wyniki: ${total} (pokazano ${this.visible().length})`
      : `Wyniki: ${total}`;
  });

  // The scroll area - exists only once the catalog is loaded
  private readonly results = viewChild<ElementRef<HTMLElement>>('results');

  constructor() {
    // Fetches only the first time in the session (see PokemonService)
    this.pokemonService.loadCatalog();

    // A new search starts at the top. Without this the area kept the old scroll position, and in a
    // dialog the first result of the new search could sit above the visible part.
    // afterRenderEffect, not effect: it touches the DOM, so it runs after Angular has rendered
    afterRenderEffect(() => {
      this.matches(); // the dependency: runs again whenever the result list changes
      const results = this.results();
      if (results) results.nativeElement.scrollTop = 0;
    });
  }

  protected showMore() {
    this.limit.update((limit) => limit + PAGE_SIZE);
  }

  protected retry() {
    this.pokemonService.loadCatalog();
  }
}

// "Farfetch’d" -> "farfetchd", "Mr. Mime" -> "mr mime", "Nidoran♀" -> "nidoran",
// "Flabébé" -> "flabebe", "Meowth (Alola)" -> "meowth alola".
// The same function runs on the query, so "farfetch'd" and "FARFETCHD" both match.
function normalize(text: string): string {
  return text
    .normalize('NFD') // é -> e + a separate accent mark...
    .replace(/\p{M}/gu, '') // ...and \p{M} = any such mark, dropped here
    .replace(/[’'.♀♂()]/g, '')
    .replace(/\s+/g, ' ') // "a   b" -> "a b", so split(' ') gives no empty words
    .toLowerCase()
    .trim();
}
