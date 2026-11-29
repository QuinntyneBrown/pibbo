import type { RandomSource } from '@pibbo/api';
import {
  checkAnswer,
  chooseNumeral,
  countedSoFar,
  numeralChoices,
  isCountComplete,
  layout,
  LARGEST_COUNT,
  RUG_SPOTS,
  SPOT_FILL,
  startRound,
  touchThing,
  type CountContent,
  type CountRound,
} from './count-round';

/** A random source that returns the given values in turn, then repeats them. */
const sequence = (...values: number[]): RandomSource => {
  let i = 0;
  return { next: () => values[i++ % values.length]! };
};

const content: CountContent = {
  numbers: [5, 7],
  toys: [
    { name: 'teddy', picture: '/t.jpg' },
    { name: 'duck', picture: '/d.jpg' },
  ],
};

describe('RUG_SPOTS', () => {
  // The largest a thing can be: 22% of a 4:3 rug's width, a fifth of a 16:10 rug's (32% of its
  // height), and a gap of at least 1% on the axis that keeps two things apart.
  const width = 22;
  const height = 32;
  const gap = 1;

  it('keeps every thing on the rug', () => {
    for (const { x, y } of RUG_SPOTS) {
      expect(x - width / 2).toBeGreaterThanOrEqual(0);
      expect(x + width / 2).toBeLessThanOrEqual(100);
      expect(y - height / 2).toBeGreaterThanOrEqual(0);
      expect(y + height / 2).toBeLessThanOrEqual(100);
    }
  });

  it('keeps every two things clear of each other', () => {
    RUG_SPOTS.forEach((a, i) =>
      RUG_SPOTS.slice(0, i).forEach((b) => {
        const apart = Math.abs(a.x - b.x) >= width + gap || Math.abs(a.y - b.y) >= height + gap;
        expect(apart).toBe(true);
      }),
    );
  });

  it('lists the spots in reading order and takes each one once', () => {
    const order = [...RUG_SPOTS].sort((a, b) => a.y - b.y || a.x - b.x);
    expect(order).toEqual([...RUG_SPOTS]);
    expect([...SPOT_FILL].sort((a, b) => a - b)).toEqual(RUG_SPOTS.map((_, i) => i));
  });

  it('has a spot for the largest count', () => {
    expect(RUG_SPOTS.length).toBeGreaterThanOrEqual(LARGEST_COUNT);
  });
});

describe('layout', () => {
  it('takes the first spots of the fill order, in reading order', () => {
    expect(layout(1)).toEqual([5]);
    expect(layout(5)).toEqual([0, 3, 5, 6, 8]);
    expect(layout(7)).toEqual([0, 1, 2, 3, 5, 6, 8]);
    expect(layout(10)).toEqual([0, 1, 2, 3, 4, 5, 6, 7, 8, 9]);
  });

  it('refuses more things than the rug has spots', () => {
    expect(() => layout(RUG_SPOTS.length + 1)).toThrow(RangeError);
    expect(() => layout(0)).toThrow(RangeError);
  });
});

describe('startRound', () => {
  it('shows as many things as the number drawn, none counted', () => {
    const round = startRound(sequence(0.99, 0.2, 0.7), content);
    expect(round.answer).toBe(7);
    expect(round.things).toHaveLength(7);
    expect(round.things.map((t) => t.cell)).toEqual([0, 1, 2, 3, 5, 6, 8]);
    expect(round.countedAs).toEqual([null, null, null, null, null, null, null]);
  });

  it('takes the number from the content only', () => {
    expect(startRound(sequence(0), content).answer).toBe(5);
  });
});

describe('touchThing', () => {
  const fresh = (): CountRound => startRound(sequence(0), content);

  it('counts an uncounted thing as the next number and speaks it', () => {
    const first = touchThing(fresh(), 3);
    expect(first.spoken).toBe(1);
    expect(first.round.countedAs[3]).toBe(1);
    const second = touchThing(first.round, 0);
    expect(second.spoken).toBe(2);
    expect(countedSoFar(second.round)).toBe(2);
  });

  it('changes nothing and speaks nothing when a counted thing is touched again', () => {
    const once = touchThing(fresh(), 1).round;
    const again = touchThing(once, 1);
    expect(again.spoken).toBeNull();
    expect(again.round).toBe(once);
  });

  it('counts two things touched together once each', () => {
    const a = touchThing(fresh(), 0);
    const b = touchThing(a.round, 4);
    expect([a.spoken, b.spoken]).toEqual([1, 2]);
    expect(countedSoFar(b.round)).toBe(2);
  });

  it('ignores a thing that is not there', () => {
    expect(touchThing(fresh(), 99).spoken).toBeNull();
  });

  it('is complete once every thing is counted', () => {
    let round = fresh();
    for (let i = 0; i < round.things.length; i++) {
      expect(isCountComplete(round)).toBe(false);
      round = touchThing(round, i).round;
    }
    expect(isCountComplete(round)).toBe(true);
  });
});

describe('numeralChoices', () => {
  it('offers three in a row with the answer in the middle', () => {
    expect(numeralChoices(7)).toEqual([6, 7, 8]);
  });

  it('keeps within 1 and the largest number', () => {
    expect(numeralChoices(1)).toEqual([1, 2, 3]);
    expect(numeralChoices(10)).toEqual([8, 9, 10]);
  });
});

/** A round of 5 with every thing counted. */
const counted = (): CountRound => {
  let round = startRound(sequence(0), content);
  for (let i = 0; i < round.things.length; i++) round = touchThing(round, i).round;
  return round;
};

describe('chooseNumeral', () => {
  it('offers the numerals once the count is complete', () => {
    const round = counted();
    expect(round.phase).toBe('choosing');
    expect(round.choices).toEqual([4, 5, 6]);
  });

  it('marks and speaks the numeral chosen', () => {
    const { round, spoken } = chooseNumeral(counted(), 6);
    expect(spoken).toBe(6);
    expect(round.chosen).toBe(6);
  });

  it('ignores a numeral not offered, and any numeral while counting', () => {
    expect(chooseNumeral(counted(), 9).spoken).toBeNull();
    expect(chooseNumeral(startRound(sequence(0), content), 5).spoken).toBeNull();
  });

  it('takes no more touches on things once counting is done', () => {
    expect(touchThing(counted(), 0).spoken).toBeNull();
  });
});

describe('checkAnswer', () => {
  const choose = (round: CountRound, n: number) => chooseNumeral(round, n).round;

  it('checks nothing until a numeral is chosen', () => {
    expect(checkAnswer(counted()).outcome).toBeNull();
  });

  it('ends the round on the right numeral', () => {
    const { round, outcome } = checkAnswer(choose(counted(), 5));
    expect(outcome).toBe('right');
    expect(round.phase).toBe('right');
  });

  it('starts the count afresh on a wrong numeral, keeping the things and the wrong answer', () => {
    const before = choose(counted(), 6);
    const { round, outcome } = checkAnswer(before);
    expect(outcome).toBe('hint');
    expect(round.phase).toBe('counting');
    expect(round.countedAs).toEqual([null, null, null, null, null]);
    expect(round.things).toEqual(before.things);
    expect(round.choices).toEqual([]);
    expect(round.chosen).toBeNull();
    expect(round.wrong).toBe(1);
  });

  it('counts afresh from one after a wrong numeral, and offers the numerals again with none chosen', () => {
    let round = checkAnswer(choose(counted(), 6)).round;
    const first = touchThing(round, 3);
    expect(first.spoken).toBe(1);
    round = first.round;
    for (const i of [0, 1, 2, 4]) round = touchThing(round, i).round;
    expect(round.phase).toBe('choosing');
    expect(round.choices).toEqual([4, 5, 6]);
    expect(round.chosen).toBeNull();
  });

  it('models the answer on the third wrong numeral, the things counted', () => {
    let round = counted();
    const outcomes = [];
    for (let i = 0; i < 3; i++) {
      if (round.phase === 'counting') {
        for (let t = 0; t < round.things.length; t++) round = touchThing(round, t).round;
      }
      const result = checkAnswer(choose(round, 4));
      outcomes.push(result.outcome);
      round = result.round;
    }
    expect(outcomes).toEqual(['hint', 'hint', 'model']);
    expect(round.phase).toBe('modelled');
    expect(round.wrong).toBe(3);
    expect(round.countedAs).toEqual([1, 2, 3, 4, 5]);
  });
});
