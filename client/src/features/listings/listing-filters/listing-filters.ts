import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { PokemonService } from '../../../core/services/pokemon-service';
import { icons } from '../../../shared/icons';
import { PickerDialog } from '../../../shared/picker-dialog/picker-dialog';
import { PokemonPicker } from '../../../shared/pokemon-picker/pokemon-picker';
import { isFiltered } from './filters-query';
import {
  ListingFilterValues,
  ListingKind,
  MaxType,
  noListingFilters,
} from '../../../types/listing';

// The on / off attribute filters, in display order
type Toggle = 'shiny' | 'costume' | 'background';

// The filter bar of the public list. It holds no state of its own: the page owns the filters
// (they live in the URL) and passes them in; every click emits the WHOLE new filter set.
// One source of truth - the bar can't drift out of sync with the URL or the list
@Component({
  selector: 'app-listing-filters',
  imports: [PickerDialog, PokemonPicker],
  templateUrl: './listing-filters.html',
  styleUrl: './listing-filters.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListingFilters {
  private pokemonService = inject(PokemonService);
  private injector = inject(Injector);

  readonly filters = input.required<ListingFilterValues>();
  readonly filtersChange = output<ListingFilterValues>();

  protected readonly icons = icons;

  private readonly pokemonDialog = viewChild.required<PickerDialog>('pokemonDialog');
  private readonly pokemonButton =
    viewChild.required<ElementRef<HTMLButtonElement>>('pokemonButton');

  // Its own computed: filters() is a new object on every URL change, dexNumber() only notifies
  // when the number itself changes
  private readonly dexNumber = computed(() => this.filters().dexNumber);

  protected readonly kinds: { label: string; kind: ListingKind | null }[] = [
    { label: 'Wszystkie', kind: null },
    { label: 'Oferują', kind: 'Have' },
    { label: 'Szukają', kind: 'Want' },
  ];

  protected readonly toggles: { label: string; key: Toggle }[] = [
    { label: 'Shiny', key: 'shiny' },
    { label: 'Kostium', key: 'costume' },
    { label: 'Tło', key: 'background' },
  ];

  protected readonly maxTypes: MaxType[] = ['Dynamax', 'Gigantamax'];

  protected readonly anyActive = computed(() => isFiltered(this.filters()));

  // "Pikachu" for ?dexNumber=25. The catalog is sorted with the base form first in each species,
  // so the first match is the plain species name (Meowth, not Meowth (Alola)).
  // Until the catalog arrives - or for a dex number it doesn't know - just "#25"
  protected readonly speciesName = computed(() => {
    const dex = this.filters().dexNumber;
    if (dex === null) return null;
    return this.pokemonService.catalog().find((p) => p.dexNumber === dex)?.name ?? `#${dex}`;
  });

  constructor() {
    // A dexNumber can come straight from the URL (a shared link, a reload) - then nobody has
    // opened the picker, which is what normally loads the catalog. loadCatalog() is idempotent.
    // untracked: the effect should rerun when dexNumber changes, not when the catalog's status does
    effect(() => {
      if (this.dexNumber() !== null) untracked(() => this.pokemonService.loadCatalog());
    });
  }

  protected setKind(kind: ListingKind | null) {
    this.emit({ kind });
  }

  protected toggle(key: Toggle) {
    this.emit({ [key]: !this.filters()[key] });
  }

  protected toggleMax(max: MaxType) {
    const current = this.filters().max;
    this.emit({
      max: current.includes(max) ? current.filter((m) => m !== max) : [...current, max],
    });
  }

  // The picker is rendered only from the first opening on. A closed DaisyUI modal is still laid
  // out, and PokemonPicker loads the whole catalog (~1.2k forms) plus its first sprites as soon as
  // it exists - every visitor of /listings would download them without ever opening the filter
  protected readonly pickerRendered = signal(false);

  protected openPokemonDialog() {
    if (this.pickerRendered()) {
      this.pokemonDialog().open();
      return;
    }
    this.pickerRendered.set(true);
    // Open only after Angular has put the picker into the dialog: showModal() focuses the
    // [autofocus] search box, and it has to exist by then. A click handler is not an injection
    // context, hence the injector
    afterNextRender(() => this.pokemonDialog().open(), { injector: this.injector });
  }

  protected pickPokemon(dexNumber: number) {
    this.emit({ dexNumber });
    this.pokemonDialog().close();
  }

  // Both buttons sit in an @if that turns false the moment they're clicked: the focused element
  // would be destroyed and focus would fall back to <body> (a keyboard user starts from the top).
  // So focus first moves to the Pokémon button, which always stays. Focus moved by code shows
  // no ring after a mouse click, so mouse users see nothing
  protected clearPokemon() {
    this.pokemonButton().nativeElement.focus();
    this.emit({ dexNumber: null });
  }

  protected clearAll() {
    this.pokemonButton().nativeElement.focus();
    this.filtersChange.emit(noListingFilters);
  }

  // A new object every time (spread), never a mutated input
  private emit(change: Partial<ListingFilterValues>) {
    this.filtersChange.emit({ ...this.filters(), ...change });
  }
}
