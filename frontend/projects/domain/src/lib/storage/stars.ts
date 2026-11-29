/** Where the stars a child earned are kept, on this device only (L2-042, ADR 0043). */
export const STARS_KEY = 'stars';

/** The most stars a game can have. */
export const STARS_MOST = 3;

const VERSION = 1;

/**
 * All that is kept: for each game finished, how many stars (1 to 3), and the lessons done. No
 * date, answer, miss or score: a star counts a finish, never a right answer.
 */
export interface StoredStars {
  readonly version: typeof VERSION;
  readonly games: Readonly<Record<string, number>>;
  readonly lessons: readonly string[];
}

/** The stars as shown: each known game's count, 0 to 3, and the known lessons done. */
export interface Stars {
  readonly games: Readonly<Record<string, number>>;
  readonly lessons: readonly string[];
}

const isCount = (n: unknown): n is number =>
  typeof n === 'number' && Number.isInteger(n) && n >= 1 && n <= STARS_MOST;

/**
 * The stars a stored value holds, for the `games` and `lessons` known. A value that is missing,
 * damaged or of another version holds none; a count that is not a whole number from 1 to 3, or
 * an id that is not known, counts as no stars (L2-042 #7).
 */
export function readStars(
  value: unknown,
  games: readonly string[],
  lessons: readonly string[],
): Stars {
  const kept = typeof value === 'object' && value !== null ? (value as Partial<StoredStars>) : {};
  const ok = kept.version === VERSION;
  const counts =
    ok && typeof kept.games === 'object' && kept.games !== null && !Array.isArray(kept.games)
      ? kept.games
      : {};
  const done = ok && Array.isArray(kept.lessons) ? kept.lessons : [];
  return {
    games: Object.fromEntries(
      games.map((id) => {
        const n = Object.hasOwn(counts, id) ? counts[id] : 0;
        return [id, isCount(n) ? n : 0];
      }),
    ),
    lessons: lessons.filter((id) => done.includes(id)),
  };
}

/** What to keep for `stars`: only the games with a star, and the lessons done. */
function keep({ games, lessons }: Stars): StoredStars {
  return {
    version: VERSION,
    games: Object.fromEntries(Object.entries(games).filter(([, n]) => n > 0)),
    lessons: [...lessons],
  };
}

/**
 * What to keep once the game `id` is finished: one star more, up to 3. It only ever adds: a
 * wrong answer, leaving or a check never takes a star away (ADR 0043 #3).
 */
export function earnGameStar(
  value: unknown,
  id: string,
  games: readonly string[],
  lessons: readonly string[],
): StoredStars {
  const stars = readStars(value, games, lessons);
  if (!games.includes(id)) return keep(stars);
  const n = Math.min(STARS_MOST, (stars.games[id] ?? 0) + 1);
  return keep({ ...stars, games: { ...stars.games, [id]: n } });
}

/** What to keep once the lesson `id` is done: its one star, earned once. */
export function earnLessonStar(
  value: unknown,
  id: string,
  games: readonly string[],
  lessons: readonly string[],
): StoredStars {
  const stars = readStars(value, games, lessons);
  const done = lessons.filter((l) => l === id || stars.lessons.includes(l));
  return keep({ ...stars, lessons: done });
}

/** Every star: each game's, and one for each lesson done. */
export function starTotal({ games, lessons }: Stars): number {
  return Object.values(games).reduce((sum, n) => sum + n, 0) + lessons.length;
}
