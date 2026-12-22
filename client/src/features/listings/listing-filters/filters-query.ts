import { ParamMap, Params } from '@angular/router';
import { ListingFilterValues, ListingKind, MaxType } from '../../../types/listing';

// The filters live in the page URL: /listings?kind=have&shiny=true&max=dynamax&dexNumber=25.
// Lowercase values: readable for a human, and the same names as the API's query parameters.
// Pure functions (no Angular state), so they are easy to unit-test.

// Maps, not object literals: obj['constructor'] would find a prototype member,
// so a hand-typed ?kind=constructor would get past the lookup
const kinds = new Map<string, ListingKind>([
  ['have', 'Have'],
  ['want', 'Want'],
]);
const maxTypes = new Map<string, MaxType>([
  ['dynamax', 'Dynamax'],
  ['gigantamax', 'Gigantamax'],
]);

// Whatever is in the URL -> valid filters. Unknown values are ignored, never an error:
// a mistyped link shows more listings instead of a broken page
export function filtersFromQuery(query: ParamMap): ListingFilterValues {
  const dex = Number(query.get('dexNumber'));
  return {
    kind: kinds.get(query.get('kind') ?? '') ?? null,
    shiny: query.get('shiny') === 'true',
    costume: query.get('costume') === 'true',
    background: query.get('background') === 'true',
    // getAll: ?max=dynamax&max=gigantamax; Set drops a repeated value
    max: [...new Set(query.getAll('max').flatMap((m) => maxTypes.get(m) ?? []))],
    dexNumber: Number.isInteger(dex) && dex > 0 ? dex : null,
  };
}

// Filters -> query params for router.navigate. null = leave the parameter out of the URL
export function filtersToQuery(filters: ListingFilterValues): Params {
  return {
    kind: filters.kind?.toLowerCase() ?? null,
    shiny: filters.shiny || null,
    costume: filters.costume || null,
    background: filters.background || null,
    max: filters.max.length ? filters.max.map((m) => m.toLowerCase()) : null,
    dexNumber: filters.dexNumber,
  };
}

// Is any filter on? (The page's empty-state text and the bar's "Wyczyść filtry" link)
export function isFiltered(f: ListingFilterValues): boolean {
  return (
    f.kind !== null ||
    f.shiny ||
    f.costume ||
    f.background ||
    f.max.length > 0 ||
    f.dexNumber !== null
  );
}
