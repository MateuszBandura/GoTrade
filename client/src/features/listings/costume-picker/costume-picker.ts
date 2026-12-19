import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { PokemonSprite } from '../../../shared/pokemon-sprite/pokemon-sprite';
import { Costume } from '../../../types/pokemon';

// Grid of one form's costumes. Like PokemonPicker it only reports the choice;
// loading the list is the parent's job (it knows which Pokemon is picked).
@Component({
  selector: 'app-costume-picker',
  imports: [PokemonSprite],
  templateUrl: './costume-picker.html',
  styleUrl: './costume-picker.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Fills the parent (PickerDialog) and scrolls inside it
  host: { class: 'flex min-h-0 flex-1 flex-col' },
})
export class CostumePicker {
  readonly costumes = input.required<Costume[]>();
  readonly selectedId = input<number | null>(null);
  // Text of the "no specific costume" tile; null = no such tile (a Have must name its costume)
  readonly noneLabel = input<string | null>(null);
  readonly shiny = input(false);

  // null = the "no specific costume" tile
  readonly selected = output<number | null>();
}
