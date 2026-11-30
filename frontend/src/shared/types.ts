export const ProblemStatus = {
  NotReviewed: 0,
  CouldntSolve: 1,
  SolvedWithHelp: 2,
  SolvedIndependently: 3,
} as const;

export type ProblemStatus = (typeof ProblemStatus)[keyof typeof ProblemStatus];

export const ReviewResult = {
  CouldntSolve: 1,
  SolvedWithHelp: 2,
  SolvedIndependently: 3,
} as const;

export type ReviewResult = (typeof ReviewResult)[keyof typeof ReviewResult];

export const SNOOZE_OPTIONS = [7, 14, 30] as const;

export const FIELD_LIMITS = {
  nameMax: 200,
  sourceMax: 100,
  urlMax: 500,
  passwordMin: 8,
} as const;

export interface ProblemSummary {
  id: number;
  name: string;
  source: string;
  url: string | null;
  status: ProblemStatus;
  nextReviewDate: string;
  reviewLevel: number;
  isArchived: boolean;
  createdAt: string;
  canUndo: boolean;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
}

export function formatProblemStatus(status: ProblemStatus): string {
  switch (status) {
    case ProblemStatus.NotReviewed:
      return 'Not Reviewed';
    case ProblemStatus.CouldntSolve:
      return "Couldn't solve";
    case ProblemStatus.SolvedWithHelp:
      return 'Solved with help';
    case ProblemStatus.SolvedIndependently:
      return 'Solved independently';
  }
}

/**
 * Returns the device's local calendar date formatted as YYYY-MM-DD (never UTC).
 */
export function getLocalDateString(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function isValidHttpUrl(value: string): boolean {
  try {
    const parsed = new URL(value);
    return parsed.protocol === 'http:' || parsed.protocol === 'https:';
  } catch {
    return false;
  }
}
