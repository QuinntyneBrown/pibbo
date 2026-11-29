import type { RandomSource } from '@pibbo/api';
import {
  addThing,
  checkTotal,
  chooseTotalAgain,
  finishAdding,
  pickTotal,
  startAddRound,
  takeThing,
  total,
  totalChoices,
  type AddRound,
} from './add-round';

const sequence = (...values: number[]): RandomSource => {
  let i = 0;
  return { next: () => values[i++ % values.length]! };
};

const times = (n: number, f: (r: AddRound) => AddRound, r: AddRound): AddRound =>
  Array.from({ length: n }).reduce<AddRound>((acc) => f(acc), r);

/** The star adds `a`, the moon adds `b`, and Done is touched. */
function played(a: number, b: number, random = sequence(0)): AddRound {
  let r = times(a, (x) => addThing(x, 'star'), startAddRound(5));
  r = times(b, (x) => addThing(x, 'moon'), r);
  return finishAdding(r, random);
}

describe('startAddRound', () => {
  it('starts with both players adding and both sets empty (ADR 0042)', () => {
    const r = startAddRound(5);
    expect(r).toEqual(
      expect.objectContaining({ phase: 'adding', sets: { star: 0, moon: 0 }, choices: [] }),
    );
    expect(r).not.toHaveProperty('turn');
  });

  it('refuses a set with no room', () => {
    expect(() => startAddRound(0)).toThrow(RangeError);
  });
});

describe('addThing and takeThing', () => {
  it('either player adds or takes away at any time, in any order (L2-008 #1, ADR 0042)', () => {
    const r = addThing(addThing(startAddRound(5), 'moon'), 'star');
    expect(r.sets).toEqual({ star: 1, moon: 1 });
    const s = addThing(addThing(r, 'moon'), 'star');
    expect(s.sets).toEqual({ star: 2, moon: 2 });
    expect(takeThing(s, 'moon').sets).toEqual({ star: 2, moon: 1 });
  });

  it("a touch changes only its own player's set, by one (L2-008 #5)", () => {
    const star3 = times(3, (x) => addThing(x, 'star'), startAddRound(5));
    const stray = addThing(star3, 'moon');
    expect(stray.sets).toEqual({ star: 3, moon: 1 });
    expect(takeThing(stray, 'moon').sets).toEqual({ star: 3, moon: 0 });
    expect(takeThing(star3, 'moon')).toBe(star3);
  });

  it('a set holds 0 to 5 things', () => {
    const full = times(7, (x) => addThing(x, 'star'), startAddRound(5));
    expect(full.sets.star).toBe(5);
    expect(addThing(full, 'star')).toBe(full);
    expect(takeThing(startAddRound(5), 'star').sets.star).toBe(0);
  });

  it('nothing is added or taken once Done is touched (L2-008 #7)', () => {
    const r = played(3, 4);
    expect(addThing(r, 'star')).toBe(r);
    expect(takeThing(r, 'moon')).toBe(r);
  });
});

describe('finishAdding', () => {
  it('waits until each set has a thing', () => {
    const empty = startAddRound(5);
    expect(finishAdding(empty, sequence(0))).toBe(empty);
    const starOnly = addThing(empty, 'star');
    expect(finishAdding(starOnly, sequence(0))).toBe(starOnly);
    const moonOnly = addThing(empty, 'moon');
    expect(finishAdding(moonOnly, sequence(0))).toBe(moonOnly);
  });

  it('then offers the total, one less and one more (L2-008 #2)', () => {
    const r = played(3, 4);
    expect(r.phase).toBe('choosing');
    expect(total(r)).toBe(7);
    expect([...r.choices].sort()).toEqual([6, 7, 8]);
  });

  it('does nothing once the players are choosing', () => {
    const r = played(3, 4);
    expect(finishAdding(r, sequence(0))).toBe(r);
  });
});

describe('totalChoices', () => {
  it('orders the choices from the random source', () => {
    expect(totalChoices(sequence(0), 7)).toEqual([6, 7, 8]);
    expect(totalChoices(sequence(0.999), 7)).toEqual([8, 7, 6]);
  });
});

describe('pickTotal, checkTotal and chooseTotalAgain', () => {
  it('only a numeral offered is picked, and only while choosing', () => {
    const r = played(3, 4);
    expect(pickTotal(r, 9)).toBe(r);
    expect(pickTotal(r, 6).picked).toBe(6);
    expect(pickTotal(startAddRound(5), 6).picked).toBeNull();
  });

  it('a wrong total waits for Try again; the sets stay and nothing stays chosen (L2-008 #3)', () => {
    const wrong = checkTotal(pickTotal(played(3, 4), 6));
    expect(wrong).toEqual(expect.objectContaining({ phase: 'retry', wrong: 1 }));
    expect(chooseTotalAgain(wrong)).toEqual(
      expect.objectContaining({ phase: 'choosing', picked: null, sets: { star: 3, moon: 4 } }),
    );
  });

  it('the right total ends the round', () => {
    expect(checkTotal(pickTotal(played(3, 4), 7)).phase).toBe('done');
  });

  it('Check with nothing chosen does nothing', () => {
    const r = played(1, 1);
    expect(checkTotal(r)).toBe(r);
  });
});
