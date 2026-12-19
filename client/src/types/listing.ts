// Enums travel as strings (JsonStringEnumConverter in the API)
export type ListingKind = 'Have' | 'Want';
export type ListingStatus = 'Active' | 'Paused' | 'Fulfilled' | 'Removed';
export type MaxType = 'None' | 'Dynamax' | 'Gigantamax';

// One listing as the API returns it (ListingDto). On a Want, a null attribute = "don't care"
export type Listing = {
  id: number;
  kind: ListingKind;
  status: ListingStatus;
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
