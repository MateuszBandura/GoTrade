// One released Pokemon form, as GET /api/pokemon lists it (PokemonDto)
export type Pokemon = {
  // Refers to the form in other requests (costumes, listings). Not stable across databases
  id: number;
  dexNumber: number;
  // Display name with the form, e.g. "Meowth (Alola)"
  name: string;
  // Sprite file stem (see PokemonSprite). null = no sprite anywhere, show a placeholder
  spriteName: string | null;
  // Per species - a hint, not a hard rule
  shinyAvailable: boolean;
  dynamaxAvailable: boolean;
  gigantamaxAvailable: boolean;
  // Any costume in our data. false = a listing can't be "in a costume" (the API rejects it)
  hasCostumes: boolean;
};

// A costume one form can wear, as GET /api/pokemon/{id}/costumes lists it (CostumeDto)
export type Costume = {
  id: number;
  // e.g. "Jan 2020"
  displayName: string;
  // This form in this costume; falls back to the plain form's sprite. null = placeholder
  spriteName: string | null;
  // Per costume: many costumes have no shiny even when the species does
  shinyAvailable: boolean;
};
