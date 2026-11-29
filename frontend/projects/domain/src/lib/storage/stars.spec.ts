import { earnGameStar, earnLessonStar, readStars, starTotal, STARS_MOST } from './stars';

const games = ['a', 'b', 'c'];
const lessons = ['count', 'read'];

describe('readStars', () => {
  it('gives each known game its stars, 0 when none, and the known lessons done', () => {
    expect(
      readStars({ version: 1, games: { a: 2, c: 3 }, lessons: ['read'] }, games, lessons),
    ).toEqual({ games: { a: 2, b: 0, c: 3 }, lessons: ['read'] });
  });

  it.each([
    null,
    undefined,
    'a',
    7,
    [],
    { games: { a: 1 }, lessons: [] },
    { version: 2, games: { a: 1 }, lessons: [] },
    { version: 1, games: 'a', lessons: 'read' },
    { version: 1, games: [1, 2], lessons: [1, null] },
  ])('treats %j as no stars', (value) => {
    expect(readStars(value, games, lessons)).toEqual({
      games: { a: 0, b: 0, c: 0 },
      lessons: [],
    });
  });

  it.each([0, -1, 4, 1.5, '2', null, Number.NaN])(
    'counts a game kept as %j as no stars, and keeps the rest',
    (count) => {
      expect(
        readStars({ version: 1, games: { a: count, b: 1 }, lessons: [] }, games, lessons).games,
      ).toEqual({ a: 0, b: 1, c: 0 });
    },
  );

  it('leaves out games and lessons that are not known, and a lesson kept twice counts once', () => {
    expect(
      readStars(
        { version: 1, games: { z: 3, a: 1 }, lessons: ['x', 'count', 'count'] },
        games,
        lessons,
      ),
    ).toEqual({ games: { a: 1, b: 0, c: 0 }, lessons: ['count'] });
  });
});

describe('earnGameStar', () => {
  it('adds one star to the game finished and keeps the rest', () => {
    expect(
      earnGameStar({ version: 1, games: { a: 1, b: 2 }, lessons: ['read'] }, 'a', games, lessons),
    ).toEqual({ version: 1, games: { a: 2, b: 2 }, lessons: ['read'] });
  });

  it('gives a first star when nothing, or something damaged, is kept', () => {
    expect(earnGameStar(null, 'b', games, lessons)).toEqual({
      version: 1,
      games: { b: 1 },
      lessons: [],
    });
    expect(earnGameStar({ version: 1, games: { b: 9 } }, 'b', games, lessons)).toEqual({
      version: 1,
      games: { b: 1 },
      lessons: [],
    });
  });

  it(`stops at ${STARS_MOST} and never takes one away`, () => {
    let kept: unknown = null;
    const counts: number[] = [];
    for (let i = 0; i < 5; i++) {
      kept = earnGameStar(kept, 'c', games, lessons);
      counts.push(readStars(kept, games, lessons).games['c']!);
    }
    expect(counts).toEqual([1, 2, 3, 3, 3]);
  });

  it('keeps what it had for a game that is not known', () => {
    const kept = { version: 1, games: { a: 2 }, lessons: [] };
    expect(earnGameStar(kept, 'z', games, lessons)).toEqual(kept);
  });
});

describe('earnLessonStar', () => {
  it('adds the lesson once, keeping every game star', () => {
    const once = earnLessonStar(
      { version: 1, games: { a: 3 }, lessons: [] },
      'read',
      games,
      lessons,
    );
    expect(once).toEqual({ version: 1, games: { a: 3 }, lessons: ['read'] });
    expect(earnLessonStar(once, 'read', games, lessons)).toEqual(once);
  });

  it('keeps what it had for a lesson that is not known', () => {
    expect(earnLessonStar(null, 'x', games, lessons)).toEqual({
      version: 1,
      games: {},
      lessons: [],
    });
  });
});

describe('starTotal', () => {
  it('adds every game star and one for each lesson done', () => {
    expect(starTotal({ games: { a: 2, b: 0, c: 3 }, lessons: ['count'] })).toBe(6);
    expect(starTotal({ games: { a: 0 }, lessons: [] })).toBe(0);
  });
});
