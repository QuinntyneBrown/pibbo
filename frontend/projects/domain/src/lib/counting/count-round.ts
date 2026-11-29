import type { RandomSource, Thing } from '@pibbo/api';
import { answerOutcome, type AnswerOutcome } from '../rounds/answer-outcome';

/** A spot on the rug: where a thing's centre lies, as a percentage of the rug's width and height. */
export interface RugSpot {
  readonly x: number;
  readonly y: number;
}

/**
 * The ten fixed spots the things lie scattered at (L2-002 #3, ADR 0038), in reading order. A
 * thing is at most 22% of the rug's width and 32% of its height, and any two spots are a thing
 * and a gap apart on one axis, so no two overlap and none leaves the rug. `count-set.scss`
 * places `rug__toy--0` to `--9` at these spots, as the mock does.
 */
export const RUG_SPOTS: readonly RugSpot[] = [
  { x: 12, y: 16.7 },
  { x: 63, y: 16.7 },
  { x: 37, y: 28 },
  { x: 88, y: 33 },
  { x: 12, y: 50 },
  { x: 63, y: 50 },
  { x: 37, y: 72 },
  { x: 88, y: 77 },
  { x: 12, y: 83.3 },
  { x: 63, y: 83.3 },
];

/** The order a round takes the spots in, so a round of any size lies scattered over the rug. */
export const SPOT_FILL: readonly number[] = [5, 0, 6, 3, 8, 1, 2, 7, 4, 9];

/** The largest number a round can ask: L2-001 says 1 to 10. */
export const LARGEST_COUNT = 10;

/** What a Count round can be made from: content, not rules. */
export interface CountContent {
  readonly numbers: readonly number[];
  readonly toys: readonly { readonly name: string; readonly picture: string }[];
}

/**
 * Where a round is: the child counts, then chooses a numeral; a wrong answer starts the count
 * afresh (`counting` again); the round ends `right` or `modelled`.
 */
export type CountPhase = 'counting' | 'choosing' | 'right' | 'modelled';

/** One Count round. Immutable: every rule returns a new value. */
export interface CountRound {
  readonly phase: CountPhase;
  /** How many things there are: the right answer. */
  readonly answer: number;
  readonly things: readonly Thing[];
  /** For each thing, the number it was counted as, or null while it is not counted. */
  readonly countedAs: readonly (number | null)[];
  /** The numerals offered once the count is complete. */
  readonly choices: readonly number[];
  /** The numeral the child has chosen, not yet checked. */
  readonly chosen: number | null;
  /** Wrong answers so far in this round. */
  readonly wrong: number;
}

function pick<T>(random: RandomSource, from: readonly T[]): T {
  return from[Math.min(from.length - 1, Math.floor(random.next() * from.length))]!;
}

/** The spots of a round of `count` things: the first `count` of `SPOT_FILL`, in reading order. */
export function layout(count: number): number[] {
  if (count < 1 || count > RUG_SPOTS.length) throw new RangeError(`cannot lay out ${count} things`);
  return SPOT_FILL.slice(0, count).sort((a, b) => a - b);
}

/** A new round: how many and which toys from the random source; where from the fixed spots. */
export function startRound(random: RandomSource, content: CountContent): CountRound {
  const answer = pick(random, content.numbers);
  const things = layout(answer).map((cell) => {
    const toy = pick(random, content.toys);
    return { cell, name: toy.name, picture: toy.picture };
  });
  return {
    phase: 'counting',
    answer,
    things,
    countedAs: things.map(() => null),
    choices: [],
    chosen: null,
    wrong: 0,
  };
}

/** How many things are counted so far. */
export function countedSoFar(round: CountRound): number {
  return round.countedAs.filter((n) => n !== null).length;
}

/** Whether every thing is counted. */
export function isCountComplete(round: CountRound): boolean {
  return countedSoFar(round) === round.things.length;
}

/** What a touch did: the round after it, and the number to speak, if any. */
export interface TouchResult {
  readonly round: CountRound;
  readonly spoken: number | null;
}

/**
 * The numerals offered (L2-001 #4): three in a row that include the answer, the answer in
 * the middle unless it is 1 or the largest (ADR 0007).
 */
export function numeralChoices(answer: number, largest = LARGEST_COUNT): number[] {
  const first = Math.max(1, Math.min(answer - 1, largest - 2));
  return [first, first + 1, first + 2];
}

/**
 * One touch, one number (L2-001): an uncounted thing is counted as the next number; a
 * counted thing, one that does not exist, or any thing once counting is done, changes
 * nothing and speaks nothing. The last thing counted offers the numerals.
 */
export function touchThing(round: CountRound, index: number): TouchResult {
  if (
    round.phase !== 'counting' ||
    index < 0 ||
    index >= round.things.length ||
    round.countedAs[index] !== null
  ) {
    return { round, spoken: null };
  }
  const next = countedSoFar(round) + 1;
  const countedAs = round.countedAs.map((n, i) => (i === index ? next : n));
  const counted: CountRound = { ...round, countedAs };
  if (!isCountComplete(counted)) return { round: counted, spoken: next };
  return {
    round: { ...counted, phase: 'choosing', choices: numeralChoices(round.answer) },
    spoken: next,
  };
}

/** What Check did: the round after it and what follows, or null when there was nothing to check. */
export interface CheckResult {
  readonly round: CountRound;
  readonly outcome: AnswerOutcome | null;
}

/**
 * Check the chosen numeral (L2-002, L2-026). Right ends the round. A wrong answer starts the
 * count afresh (ADR 0038): every count is cleared and the numerals go until the child has
 * counted every thing again; the same things stay and the wrong answers are kept. The third
 * wrong one is modelled, with the things still counted.
 */
export function checkAnswer(round: CountRound): CheckResult {
  if (round.phase !== 'choosing' || round.chosen === null) return { round, outcome: null };
  const outcome = answerOutcome(round.wrong, round.chosen === round.answer);
  if (outcome === 'right') return { round: { ...round, phase: 'right' }, outcome };
  const wrong = round.wrong + 1;
  if (outcome === 'model')
    return { round: { ...round, phase: 'modelled', wrong, chosen: null }, outcome };
  return {
    round: {
      ...round,
      phase: 'counting',
      wrong,
      countedAs: round.things.map(() => null),
      choices: [],
      chosen: null,
    },
    outcome,
  };
}

/** The child chooses a numeral, which is spoken. Only while choosing, and only one offered. */
export function chooseNumeral(round: CountRound, numeral: number): TouchResult {
  if (round.phase !== 'choosing' || !round.choices.includes(numeral)) {
    return { round, spoken: null };
  }
  return { round: { ...round, chosen: numeral }, spoken: numeral };
}
