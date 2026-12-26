// Enums travel as strings (JsonStringEnumConverter in the API)
export type Team = 'Mystic' | 'Valor' | 'Instinct';

// A trainer's public profile (TrainerProfileDto). Never the friend code - the API doesn't send it
export type TrainerProfile = {
  // The stored spelling, even when the URL had another one (/trainers/OJEJ -> "ojej")
  username: string;
  // null = the trainer hasn't set it
  team: Team | null;
  level: number | null;
  // UTC, ISO 8601
  memberSince: string;
};
