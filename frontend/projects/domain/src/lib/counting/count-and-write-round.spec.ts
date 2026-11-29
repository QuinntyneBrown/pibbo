import type { RandomSource, Stroke } from '@pibbo/api';
import {
  addStroke,
  checkNumeral,
  clearDigits,
  clearStrokes,
  countNumber,
  digitsOf,
  hasWriting,
  hintDone,
  nextNumber,
  startCountAndWriteRound,
  targetShown,
  useKeys,
  usePad,
  writeDigit,
  type CountAndWriteRound,
} from './count-and-write-round';
import { numeralOutline } from './numeral-glyphs';

/** A random source that always returns `value`. */
const always = (value: number): RandomSource => ({ next: () => value });

const content = { numbers: [14, 7] };
const scribble: Stroke = [
  { x: 5, y: 5 },
  { x: 195, y: 115 },
  { x: 5, y: 115 },
  { x: 195, y: 5 },
];

/** A round of `target` counted along to the number before it. */
function writing(target = 14): CountAndWriteRound {
  let round = startCountAndWriteRound(always(0), { numbers: [target] });
  for (let n = 1; n < target; n++) round = countNumber(round, n).round;
  return round;
}

function keyed(round: CountAndWriteRound, digits: string): CountAndWriteRound {
  return [...digits].reduce((r, d) => writeDigit(r, Number(d)).round, useKeys(round));
}

describe('startCountAndWriteRound', () => {
  it('picks the target from the content with the random source, nothing counted or written', () => {
    const round = startCountAndWriteRound(always(0), content);
    expect(round).toEqual({
      phase: 'counting',
      target: 14,
      reached: 0,
      mode: 'pad',
      strokes: [],
      written: [],
      wrong: 0,
    });
    expect(startCountAndWriteRound(always(0.99), content).target).toBe(7);
  });

  it('refuses a target outside 2 to 20', () => {
    expect(() => startCountAndWriteRound(always(0), { numbers: [1] })).toThrowError(RangeError);
    expect(() => startCountAndWriteRound(always(0), { numbers: [21] })).toThrowError(RangeError);
  });
});

describe('countNumber', () => {
  it('counts only the next number and says it (L2-003 #2)', () => {
    let round = startCountAndWriteRound(always(0), content);
    expect(nextNumber(round)).toBe(1);
    const first = countNumber(round, 1);
    expect(first.spoken).toBe(1);
    round = first.round;
    expect(round.reached).toBe(1);
    expect(nextNumber(round)).toBe(2);
  });

  it('ignores a done number, a later number and the target: one touch, one number', () => {
    let round = startCountAndWriteRound(always(0), content);
    for (let n = 1; n <= 6; n++) round = countNumber(round, n).round;
    for (const n of [3, 6, 8, 14, 20, 0, -1]) {
      const touch = countNumber(round, n);
      expect(touch.spoken).toBeNull();
      expect(touch.round).toBe(round);
    }
  });

  it('ends the counting at the number before the target (L2-003 #3)', () => {
    const round = writing(14);
    expect(round.phase).toBe('writing');
    expect(round.reached).toBe(13);
    expect(nextNumber(round)).toBeNull();
    expect(countNumber(round, 14).spoken).toBeNull();
  });

  it('asks for 2 after counting 1 alone', () => {
    const round = writing(2);
    expect(round.phase).toBe('writing');
    expect(round.reached).toBe(1);
  });
});

describe('the write pad', () => {
  it('keeps each stroke while writing, and Clear wipes them (L2-004 #1)', () => {
    let round = writing();
    expect(hasWriting(round)).toBe(false);
    expect(targetShown(round)).toBe(false);
    round = addStroke(round, scribble);
    round = addStroke(round, [{ x: 1, y: 1 }]);
    expect(round.strokes.length).toBe(2);
    expect(targetShown(round)).toBe(true);
    round = clearStrokes(round);
    expect(round.strokes).toEqual([]);
    expect(targetShown(round)).toBe(false);
  });

  it('takes no stroke while counting, with no points, or on the keys', () => {
    const counting = startCountAndWriteRound(always(0), content);
    expect(addStroke(counting, scribble)).toBe(counting);
    const round = writing();
    expect(addStroke(round, [])).toBe(round);
    const keys = useKeys(round);
    expect(addStroke(keys, scribble)).toBe(keys);
  });

  it('accepts strokes that write the target, and the round is right (L2-004 #2)', () => {
    const round = numeralOutline(14).reduce(addStroke, writing());
    const { round: after, outcome } = checkNumeral(round);
    expect(outcome).toBe('right');
    expect(after.phase).toBe('right');
    expect(targetShown(after)).toBe(true);
  });

  it('clears the strokes after a wrong numeral and the child writes again (L2-004 #3)', () => {
    const { round, outcome } = checkNumeral(addStroke(writing(), scribble));
    expect(outcome).toBe('hint');
    expect(round.phase).toBe('writing');
    expect(round.strokes).toEqual([]);
    expect(round.wrong).toBe(1);
    expect(round.reached).toBe(13);
  });

  it('models the third wrong numeral', () => {
    let round = writing();
    for (let i = 0; i < 2; i++) round = checkNumeral(addStroke(round, scribble)).round;
    const { round: after, outcome } = checkNumeral(addStroke(round, scribble));
    expect(outcome).toBe('model');
    expect(after.phase).toBe('modelled');
    expect(after.wrong).toBe(3);
  });

  it('has nothing to check with no strokes', () => {
    const round = writing();
    expect(checkNumeral(round)).toEqual({ round, outcome: null });
  });
});

describe('the number keys, the fallback (L2-004 #5)', () => {
  it('swaps the pad for the keys and back, keeping what each holds', () => {
    let round = addStroke(writing(), scribble);
    round = useKeys(round);
    expect(round.mode).toBe('keys');
    expect(hasWriting(round)).toBe(false);
    round = writeDigit(round, 1).round;
    round = usePad(round);
    expect(round.mode).toBe('pad');
    expect(round.strokes.length).toBe(1);
    expect(useKeys(round).written).toEqual([1]);
  });

  it('writes and says each digit, ignores a third, and Clear empties the boxes', () => {
    let round = useKeys(writing());
    const touch = writeDigit(round, 1);
    expect(touch.spoken).toBe(1);
    round = writeDigit(touch.round, 4).round;
    expect(round.written).toEqual([1, 4]);
    expect(writeDigit(round, 7)).toEqual({ round, spoken: null });
    expect(clearDigits(round).written).toEqual([]);
  });

  it('takes no digit on the pad or while counting', () => {
    const round = writing();
    expect(writeDigit(round, 1).spoken).toBeNull();
    expect(writeDigit(startCountAndWriteRound(always(0), content), 1).spoken).toBeNull();
  });

  it('accepts 1 then 4 for 14, and 7 alone for 7', () => {
    expect(checkNumeral(keyed(writing(14), '14')).outcome).toBe('right');
    expect(checkNumeral(keyed(writing(7), '7')).outcome).toBe('right');
  });

  it('clears the boxes after 4 then 1 and hints, then the child writes again', () => {
    const { round, outcome } = checkNumeral(keyed(writing(14), '41'));
    expect(outcome).toBe('hint');
    expect(round.phase).toBe('hinting');
    expect(round.written).toEqual([]);
    expect(writeDigit(round, 1).spoken).toBeNull();
    expect(hintDone(round).phase).toBe('writing');
  });

  it('models the third wrong numeral with the answer in the boxes', () => {
    let round = writing(14);
    for (let i = 0; i < 2; i++) round = hintDone(checkNumeral(keyed(round, '41')).round);
    const { round: after, outcome } = checkNumeral(keyed(round, '41'));
    expect(outcome).toBe('model');
    expect(after.written).toEqual([1, 4]);
  });
});

describe('digitsOf', () => {
  it('splits a number into its digits', () => {
    expect(digitsOf(14)).toEqual([1, 4]);
    expect(digitsOf(7)).toEqual([7]);
    expect(digitsOf(20)).toEqual([2, 0]);
  });
});
