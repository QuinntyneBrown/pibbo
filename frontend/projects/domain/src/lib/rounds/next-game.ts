import type { Activity } from '@pibbo/api';

/** Something missed to play again, or a game not yet asked about (L2-040 #1, #2). */
export type NextGameKind = 'practise' | 'ready';

export interface NextGame {
  readonly kind: NextGameKind;
  readonly activity: Activity;
}

/**
 * The one game the check's results suggest (ADR 0040), from the ids asked and the ids answered
 * right, and nothing else: the first activity missed, else the first not asked, each in Home's
 * order. Home's order stands in until a lesson order is decided. Null when every activity was
 * asked and answered right.
 */
export function nextGame(
  asked: readonly string[],
  right: readonly string[],
  activities: readonly Activity[],
): NextGame | null {
  const missed = activities.find((a) => asked.includes(a.id) && !right.includes(a.id));
  if (missed) return { kind: 'practise', activity: missed };
  const unasked = activities.find((a) => !asked.includes(a.id));
  return unasked ? { kind: 'ready', activity: unasked } : null;
}
