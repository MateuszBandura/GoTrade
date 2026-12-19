import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Costume, Pokemon } from '../../types/pokemon';

// idle = nothing asked yet. One status instead of separate isLoading / hasError flags:
// "loading AND error at once" can't even be written down
export type CatalogStatus = 'idle' | 'loading' | 'loaded' | 'error';

// The Pokemon catalog is reference data: the same for everyone, changes only when the importer runs.
// So it's fetched once per session (~1.2k forms, ~27 KB compressed) and filtered in the browser.
@Injectable({
  providedIn: 'root',
})
export class PokemonService {
  private http = inject(HttpClient);

  private readonly pokemonUrl = environment.apiUrl + 'pokemon';

  // Writable inside the service only. Components get read-only views below,
  // so the only way to change the catalog is through this service
  private readonly catalogState = signal<Pokemon[]>([]);
  private readonly statusState = signal<CatalogStatus>('idle');

  readonly catalog = this.catalogState.asReadonly();
  readonly status = this.statusState.asReadonly();

  // Safe to call from every component that needs the catalog: it fetches only the first time.
  // After an error it may be called again (a "try again" button).
  loadCatalog(): void {
    if (this.statusState() === 'loading' || this.statusState() === 'loaded') return;

    this.statusState.set('loading');
    // No unsubscribe needed: an HttpClient request completes after its one response.
    // errorInterceptor has already shown a toast for the error - here we only remember it
    this.http.get<Pokemon[]>(this.pokemonUrl).subscribe({
      next: (pokemon) => {
        this.catalogState.set(pokemon);
        this.statusState.set('loaded');
      },
      error: () => this.statusState.set('error'),
    });
  }

  // Costumes of one form. Not cached here: a component asks only for the Pokemon the user picked,
  // and holds the result itself (rxResource in the listing form)
  getCostumes(pokemonId: number): Observable<Costume[]> {
    return this.http.get<Costume[]>(`${this.pokemonUrl}/${pokemonId}/costumes`);
  }
}
