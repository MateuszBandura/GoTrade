// Enums travel as strings (JsonStringEnumConverter in the API)
export type ListingKind = 'Have' | 'Want';
export type ListingStatus = 'Active' | 'Paused' | 'Fulfilled' | 'Removed';
// What the author may set by hand (PATCH, UpdateListingStatusDto): pause and resume.
// Removed comes from DELETE, Fulfilled will come from trades
export type EditableListingStatus = Extract<ListingStatus, 'Active' | 'Paused'>;
export type MaxType = 'None' | 'Dynamax' | 'Gigantamax';

// One listing as the API returns it (ListingDto). On a Want, a null attribute = "don't care"
export type Listing = {
  id: number;
  kind: ListingKind;
  status: ListingStatus;
  // The author. Never the friend code - the API doesn't send it
  trainerUsername: string;
  pokemonId: number;
  pokemonName: string;
  dexNumber: number;
  // The costume's sprite when a costume is chosen, otherwise the form's. null = placeholder
  spriteName: string | null;
  isShiny: boolean | null;
  hasCostume: boolean | null;
  costumeId: number | null;
  costumeName: string | null;
  maxType: MaxType | null;
  hasBackground: boolean | null;
  notes: string | null;
  // UTC, ISO 8601
  createdAt: string;
};

// Body of POST /api/trainers/me/listings (CreateListingDto).
// A Have must set every attribute; on a Want null = "don't care"
export type CreateListing = {
  pokemonId: number;
  kind: ListingKind;
  isShiny: boolean | null;
  hasCostume: boolean | null;
  // Optional even with hasCostume = true: a costume missing from our list goes into notes
  costumeId: number | null;
  maxType: MaxType | null;
  hasBackground: boolean | null;
  notes: string | null;
};

// What the public list is filtered by (GET /api/listings, ListingFilters in the API).
// The attribute filters only switch "yes" on: false = no filter, not "must be false"
export type ListingFilterValues = {
  kind: ListingKind | null;
  shiny: boolean;
  costume: boolean;
  background: boolean;
  // Dynamax and / or Gigantamax: any of them. Empty = no filter
  max: MaxType[];
  // A species: every form of it. null = no filter
  dexNumber: number | null;
};

export const noListingFilters: ListingFilterValues = {
  kind: null,
  shiny: false,
  costume: false,
  background: false,
  max: [],
  dexNumber: null,
};
