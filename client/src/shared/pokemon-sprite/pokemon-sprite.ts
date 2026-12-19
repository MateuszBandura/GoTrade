import { ChangeDetectionStrategy, Component, computed, input, linkedSignal } from '@angular/core';
import { environment } from '../../environments/environment';

// One Pokemon sprite, or a placeholder when there is none.
// Size comes from the parent: <app-pokemon-sprite class="size-16" ... />
// A plain <img>, not NgOptimizedImage: sprites have different aspect ratios (99x107, 107x126...),
// and NgOptimizedImage wants width/height that match each file.
@Component({
  selector: 'app-pokemon-sprite',
  imports: [],
  templateUrl: './pokemon-sprite.html',
  styleUrl: './pokemon-sprite.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // A custom element is inline by default - and an inline element ignores width / height
  host: { class: 'block' },
})
export class PokemonSprite {
  // File stem from the API (PokemonDto / CostumeDto.spriteName). null = no sprite exists
  readonly spriteName = input.required<string | null>();
  // Empty alt = decorative (the name is already written next to the sprite)
  readonly alt = input.required<string>();
  readonly shiny = input(false);

  // pogo_assets naming: {stem}.icon.png, shiny {stem}.s.icon.png
  private readonly src = computed(() => {
    const stem = this.spriteName();
    if (stem === null) return null;
    return environment.spritesUrl + stem + (this.shiny() ? '.s' : '') + '.icon.png';
  });

  // Set when the file fails to load (e.g. a shiny file that doesn't exist).
  // linkedSignal, not signal: it goes back to false by itself whenever src changes,
  // so the next Pokemon shown in this component gets a fresh try
  protected readonly failed = linkedSignal({ source: this.src, computation: () => false });

  // What the template shows: a URL, or null = placeholder
  protected readonly visibleSrc = computed(() => (this.failed() ? null : this.src()));
}
