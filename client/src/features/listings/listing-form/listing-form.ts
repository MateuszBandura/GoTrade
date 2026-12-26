import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import {
  FieldTree,
  form,
  FormField,
  FormRoot,
  maxLength,
  required,
  TreeValidationResult,
  ValidationError,
} from '@angular/forms/signals';
import { Router } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { firstValueFrom } from 'rxjs';
import { ListingService } from '../../../core/services/listing-service';
import { PokemonService } from '../../../core/services/pokemon-service';
import { PickerDialog } from '../../../shared/picker-dialog/picker-dialog';
import { PokemonPicker } from '../../../shared/pokemon-picker/pokemon-picker';
import { PokemonSprite } from '../../../shared/pokemon-sprite/pokemon-sprite';
import { CreateListing, ListingKind, MaxType } from '../../../types/listing';
import { Pokemon } from '../../../types/pokemon';
import { CostumePicker } from '../costume-picker/costume-picker';

// A radio stores the string from its value attribute, so the form thinks in what the user sees
// ('yes' / 'no' / 'any') and the conversion to the API's true / false / null happens once, on submit
type Choice = 'yes' | 'no' | 'any';
type MaxChoice = MaxType | 'any';

type ListingFormModel = {
  kind: ListingKind;
  // Set by the picker, not by an input
  pokemonId: number | null;
  isShiny: Choice;
  hasCostume: Choice;
  // null = no specific costume (a Have must pick one before sending; on a Want = any costume)
  costumeId: number | null;
  maxType: MaxChoice;
  hasBackground: Choice;
  notes: string;
};

type Attributes = Pick<
  ListingFormModel,
  'isShiny' | 'hasCostume' | 'costumeId' | 'maxType' | 'hasBackground'
>;

// Same limit as [StringLength(500)] on CreateListingDto.Notes
const NOTES_MAX = 500;

// A Have is one real Pokemon - "don't care" makes no sense, and "no" is by far the common case.
// A Want starts from "don't care" and the user narrows down only what matters to him.
function attributeDefaults(kind: ListingKind): Attributes {
  return kind === 'Have'
    ? { isShiny: 'no', hasCostume: 'no', costumeId: null, maxType: 'None', hasBackground: 'no' }
    : { isShiny: 'any', hasCostume: 'any', costumeId: null, maxType: 'any', hasBackground: 'any' };
}

// Have -> Want keeps everything (every Have value is valid on a Want). Want -> Have keeps everything
// except "don't care", which a Have can't say - those become the Have defaults
function attributesFor(kind: ListingKind, model: ListingFormModel): Partial<Attributes> {
  if (kind === 'Want') return {};
  const defaults = attributeDefaults('Have');
  return {
    isShiny: model.isShiny === 'any' ? defaults.isShiny : model.isShiny,
    hasCostume: model.hasCostume === 'any' ? defaults.hasCostume : model.hasCostume,
    maxType: model.maxType === 'any' ? defaults.maxType : model.maxType,
    hasBackground: model.hasBackground === 'any' ? defaults.hasBackground : model.hasBackground,
  };
}

function emptyModel(kind: ListingKind): ListingFormModel {
  return { kind, pokemonId: null, ...attributeDefaults(kind), notes: '' };
}

@Component({
  selector: 'app-listing-form',
  imports: [FormField, FormRoot, PickerDialog, PokemonPicker, PokemonSprite, CostumePicker],
  templateUrl: './listing-form.html',
  styleUrl: './listing-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListingForm {
  private pokemonService = inject(PokemonService);
  private listingService = inject(ListingService);
  private toastr = inject(ToastrService);
  private router = inject(Router);

  protected readonly notesMax = NOTES_MAX;

  protected readonly model = signal<ListingFormModel>(emptyModel('Have'));

  // Only what the UI doesn't already prevent: every radio group always has a value, unavailable
  // Max options aren't offered, costumes come from the form's own list. The API checks it all again.
  protected readonly listingForm = form(
    this.model,
    (p) => {
      required(p.pokemonId, { message: 'Wybierz Pokémona' });
      // A Have is one real Pokemon - its costume is a specific one (CK_TradeListing_HaveCostumeChosen).
      // A Want may leave it open = any costume
      required(p.costumeId, {
        message: 'Wybierz kostium',
        when: ({ valueOf }) => valueOf(p.kind) === 'Have' && valueOf(p.hasCostume) === 'yes',
      });
      maxLength(p.notes, NOTES_MAX, {
        message: `Notatka może mieć najwyżej ${NOTES_MAX} znaków`,
      });
    },
    { submission: { action: (root) => this.submit(root) } },
  );

  protected readonly isWant = computed(() => this.model().kind === 'Want');

  // A separate computed so typing a note doesn't count as "a new Pokemon" for what reads it below:
  // a computed only notifies when its value really changes
  private readonly pokemonId = computed(() => this.model().pokemonId);

  // Only the id lives in the model; the rest is looked up in the catalog (one source of truth)
  protected readonly pokemon = computed(() => {
    const id = this.pokemonId();
    return this.pokemonService.catalog().find((p) => p.id === id) ?? null;
  });

  // Most forms (~1060 of ~1180) have no costumes - for those there is nothing to ask for
  private readonly costumeSourceId = computed(() => {
    const pokemon = this.pokemon();
    return pokemon?.hasCostumes ? pokemon.id : undefined;
  });

  // Re-fetched whenever another Pokemon is picked; an older request still on its way is cancelled,
  // so a slow answer for the previous Pokemon can't overwrite the current list.
  // undefined = nothing picked, or a form without costumes = no request at all
  protected readonly costumes = rxResource({
    params: () => this.costumeSourceId(),
    stream: ({ params: id }) => this.pokemonService.getCostumes(id),
    defaultValue: [],
  });

  // value() THROWS while the resource is in the error state - so read it only outside of it
  protected readonly costumeList = computed(() =>
    this.costumes.status() === 'error' ? [] : this.costumes.value(),
  );

  protected readonly costume = computed(() => {
    const { hasCostume, costumeId } = this.model();
    if (hasCostume !== 'yes') return null;
    return this.costumeList().find((c) => c.id === costumeId) ?? null;
  });

  // Same rule as ListingDto.SpriteName: the costume's sprite, otherwise the form's
  protected readonly previewSprite = computed(
    () => this.costume()?.spriteName ?? this.pokemon()?.spriteName ?? null,
  );

  // A costume without a shiny sprite would show the "?" placeholder - the plain costume is closer
  // (the same rule as the costume grid)
  protected readonly previewShiny = computed(
    () => this.model().isShiny === 'yes' && (this.costume()?.shinyAvailable ?? true),
  );

  // Only a hint - the API deliberately doesn't block shiny (our shiny data is stale)
  protected readonly shinyUnknown = computed(() => {
    if (this.model().isShiny !== 'yes') return false;
    const costume = this.costume();
    if (costume) return !costume.shinyAvailable;
    return this.pokemon()?.shinyAvailable === false;
  });

  // Only a Want may leave the costume open; a Have must pick one from the list
  protected readonly costumeNoneLabel = computed(() => (this.isWant() ? 'Dowolny kostium' : null));

  // Dynamax / Gigantamax and a costume exclude each other (no such Pokemon in the game today;
  // the API has the same rule). Whichever is picked first hides the other group entirely
  protected readonly isMaxForm = computed(() => {
    const maxType = this.model().maxType;
    return maxType === 'Dynamax' || maxType === 'Gigantamax';
  });
  protected readonly inCostume = computed(() => this.model().hasCostume === 'yes');

  private readonly pokemonDialog = viewChild.required<PickerDialog>('pokemonDialog');
  private readonly costumeDialog = viewChild.required<PickerDialog>('costumeDialog');

  // Switching Have <-> Want keeps what the user entered (see attributesFor)
  protected setKind(kind: ListingKind) {
    this.model.update((m) => ({ ...m, kind, ...attributesFor(kind, m) }));
  }

  protected openPokemonDialog() {
    this.pokemonDialog().open();
  }

  protected openCostumeDialog() {
    this.costumeDialog().open();
  }

  protected selectPokemon(pokemon: Pokemon) {
    // What the new Pokemon can't have goes back to the default - otherwise a hidden field
    // would still hold e.g. "costume: yes" and the API would answer 400
    this.model.update((m) => {
      const defaults = attributeDefaults(m.kind);
      return {
        ...m,
        pokemonId: pokemon.id,
        hasCostume: pokemon.hasCostumes ? m.hasCostume : defaults.hasCostume,
        // Costumes belong to one form - the old choice means nothing for the new Pokemon
        costumeId: null,
        maxType: maxAvailable(m.maxType, pokemon) ? m.maxType : defaults.maxType,
      };
    });
    // Closing a <dialog> returns the focus to the button that opened it - nothing to do by hand
    this.pokemonDialog().close();
  }

  protected selectCostume(costumeId: number | null) {
    this.model.update((m) => ({ ...m, costumeId }));
    this.costumeDialog().close();
  }

  private async submit(root: FieldTree<ListingFormModel>): Promise<TreeValidationResult> {
    const model = this.model();
    // Can't happen - action runs only when the form is valid - but it narrows the type
    if (model.pokemonId === null) return undefined;

    try {
      const listing = await firstValueFrom(
        this.listingService.create(toCreateListing(model, model.pokemonId)),
      );
      this.toastr.success(`Dodano ogłoszenie: ${listing.pokemonName}`);
    } catch (error) {
      // 0 / 401 / 500: errorInterceptor has already told the user (toast or redirect). POST never
      // returns a 404 here (the interceptor leaves non-GET 404s to the caller).
      // Returning an error here would also make the form invalid until some value changed -
      // and an invalid form doesn't run the action, so "try again" would silently do nothing
      if (error instanceof HttpErrorResponse && error.status !== 400) return undefined;
      return serverErrors(error, root);
    }

    // Back to the listings page - the new one is at the top of "Moje ogłoszenia"
    await this.router.navigateByUrl('/listings');
    return undefined;
  }
}

function maxAvailable(maxType: MaxChoice, pokemon: Pokemon): boolean {
  if (maxType === 'Dynamax') return pokemon.dynamaxAvailable;
  if (maxType === 'Gigantamax') return pokemon.gigantamaxAvailable;
  return true;
}

function toBool(choice: Choice): boolean | null {
  return choice === 'any' ? null : choice === 'yes';
}

function toCreateListing(model: ListingFormModel, pokemonId: number): CreateListing {
  const notes = model.notes.trim();
  return {
    pokemonId,
    kind: model.kind,
    isShiny: toBool(model.isShiny),
    hasCostume: toBool(model.hasCostume),
    // A costume picked earlier and then "no costume" -> it must not be sent
    costumeId: model.hasCostume === 'yes' ? model.costumeId : null,
    maxType: model.maxType === 'any' ? null : model.maxType,
    hasBackground: toBool(model.hasBackground),
    notes: notes || null,
  };
}

// The 400 from the API is a ValidationProblem: { errors: { "IsShiny": ["..."], ... } }.
// Its messages are English (the API is a contract, not UI), so each field gets a Polish message
// here and the error is attached to that field. The form checks the same rules first, so this
// happens only when something changed in between (e.g. the catalog after an import).
function serverErrors(error: unknown, root: FieldTree<ListingFormModel>): TreeValidationResult {
  const general: ValidationError.WithOptionalFieldTree = {
    kind: 'server',
    message: 'Nie udało się dodać ogłoszenia, spróbuj ponownie',
  };
  // Not an HTTP error at all = a bug on our side; other statuses never get here (see submit)
  if (!(error instanceof HttpErrorResponse)) return general;

  // Keys lower-cased: ModelState says "IsShiny", a JSON binding error may say "$.isShiny"
  const fields: Record<string, ValidationError.WithOptionalFieldTree> = {
    pokemonid: {
      kind: 'server',
      message: 'Tego Pokémona nie można wystawić',
      fieldTree: root.pokemonId,
    },
    isshiny: { kind: 'server', message: 'Wybierz, czy jest shiny', fieldTree: root.isShiny },
    hascostume: {
      kind: 'server',
      message: 'Ten wybór kostiumu nie pasuje do Pokémona',
      fieldTree: root.hasCostume,
    },
    costumeid: {
      kind: 'server',
      message: 'Wybierz kostium z listy',
      // On costumeId itself: a returned error clears only when ITS field changes,
      // so picking another costume must be enough to make the form sendable again
      fieldTree: root.costumeId,
    },
    maxtype: {
      kind: 'server',
      // Two causes now: the form isn't available, or Max together with a costume
      message: 'Ta forma nie pasuje do ogłoszenia',
      fieldTree: root.maxType,
    },
    hasbackground: {
      kind: 'server',
      message: 'Wybierz, czy ma tło',
      fieldTree: root.hasBackground,
    },
    notes: { kind: 'server', message: 'Nieprawidłowa notatka', fieldTree: root.notes },
  };

  const keys = Object.keys(error.error?.errors ?? {}).map((key) =>
    key.replace(/^\$\./, '').toLowerCase(),
  );
  const known = keys.filter((key) => key in fields).map((key) => fields[key]);

  // Anything we can't place (e.g. "kind") still has to be shown - on the whole form
  return known.length === keys.length && known.length > 0 ? known : [...known, general];
}
