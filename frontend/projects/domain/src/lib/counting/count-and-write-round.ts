import type { RandomSource, Stroke } from '@pibbo/api';
import { answerOutcome, type AnswerOutcome } from '../rounds/answer-outcome';
import { recogniseNumeral } from './recognise-numeral';

/** The number track runs from 1 to 20 (L2-003, ADR 0045). */
export const TRACK_LENGTH = 20;

/** The smallest target: there is at least one number to count along before it. */
export const SMALLEST_TARGET = 2;

/** The number keys have two boxes: a third digit is ignored (L2-004 #5). */
export const MAX_DIGITS = 2;

/** What a Count and write round can be made from: content, not rules. */
export interface CountAndWriteContent {
  /** The targets a round can ask, each 2 to 20. */
  readonly numbers: readonly number[];
}

/**
 * Where a round is: the child counts along the track, then writes the target; a wrong numeral
 * on the number keys has Pibbo show the right touches (`hinting`) before the child writes
 * again; the round ends `right` or `modelled` (ADR 0045).
 */
export type CountAndWritePhase = 'counting' | 'writing' | 'hinting' | 'right' | 'modelled';

/** How the child writes: on the write pad, or with the number keys, the tap-only fallback. */
export type WritingMode = 'pad' | 'keys';

/** One Count and write round. Immutable: every rule returns a new value. */
export interface CountAndWriteRound {
  readonly phase: CountAndWritePhase;
  /** The number to write, 2 to 20. */
  readonly target: number;
  /** How many numbers of the track are counted: 1 to `reached` are done. */
  readonly reached: number;
  readonly mode: WritingMode;
  /** The strokes on the write pad, in write pad units. */
  readonly strokes: readonly Stroke[];
  /** The digits written with the number keys, at most two. */
  readonly written: readonly number[];
  /** Wrong answers so far in this round. */
  readonly wrong: number;
}

/** What a touch did: the round after it, and the number to speak, if any. */
export interface CountAndWriteTouch {
  readonly round: CountAndWriteRound;
  readonly spoken: number | null;
}

/** A new round: the target from the content's numbers, by the random source. */
export function startCountAndWriteRound(
  random: RandomSource,
  content: CountAndWriteContent,
): CountAndWriteRound {
  const { numbers } = content;
  const target = numbers[Math.min(numbers.length - 1, Math.floor(random.next() * numbers.length))]!;
  if (!Number.isInteger(target) || target < SMALLEST_TARGET || target > TRACK_LENGTH) {
    throw new RangeError(`cannot ask for ${target}`);
  }
  return {
    phase: 'counting',
    target,
    reached: 0,
    mode: 'pad',
    strokes: [],
    written: [],
    wrong: 0,
  };
}

/** The number that takes the next touch while counting, or null once the count is done. */
export function nextNumber(round: CountAndWriteRound): number | null {
  return round.phase === 'counting' ? round.reached + 1 : null;
}

/**
 * One touch, one number (L2-003 #2): only the next number counts, and it is spoken; a done
 * number, a later one, the target, or any touch once counting is done changes nothing. The
 * number before the target ends the counting.
 */
export function countNumber(round: CountAndWriteRound, n: number): CountAndWriteTouch {
  if (n !== nextNumber(round)) return { round, spoken: null };
  const phase = n === round.target - 1 ? 'writing' : 'counting';
  return { round: { ...round, reached: n, phase }, spoken: n };
}

/** A stroke drawn on the pad is kept, only while writing on the pad and only if it has points. */
export function addStroke(round: CountAndWriteRound, stroke: Stroke): CountAndWriteRound {
  if (round.phase !== 'writing' || round.mode !== 'pad' || stroke.length === 0) return round;
  return { ...round, strokes: [...round.strokes, stroke] };
}

/** Clear wipes the pad, only while writing. */
export function clearStrokes(round: CountAndWriteRound): CountAndWriteRound {
  return round.phase === 'writing' && round.strokes.length > 0 ? { ...round, strokes: [] } : round;
}

/** The number keys take the pad's place (ADR 0045 #7); what was drawn stays on the pad. */
export function useKeys(round: CountAndWriteRound): CountAndWriteRound {
  return round.phase === 'writing' && round.mode === 'pad' ? { ...round, mode: 'keys' } : round;
}

/** The pencil brings the pad back; what was keyed stays in the boxes. */
export function usePad(round: CountAndWriteRound): CountAndWriteRound {
  return round.phase === 'writing' && round.mode === 'keys' ? { ...round, mode: 'pad' } : round;
}

/** The digits of a number, most significant first: 14 is [1, 4]. */
export function digitsOf(n: number): number[] {
  return String(n).split('').map(Number);
}

/**
 * The child touches a number key (L2-004 #5): the digit is written in the next box and
 * spoken. Only while writing with the keys, only a digit 0 to 9, and never a third.
 */
export function writeDigit(round: CountAndWriteRound, digit: number): CountAndWriteTouch {
  if (
    round.phase !== 'writing' ||
    round.mode !== 'keys' ||
    !Number.isInteger(digit) ||
    digit < 0 ||
    digit > 9 ||
    round.written.length >= MAX_DIGITS
  ) {
    return { round, spoken: null };
  }
  return { round: { ...round, written: [...round.written, digit] }, spoken: digit };
}

/** Clear empties the boxes, only while writing. */
export function clearDigits(round: CountAndWriteRound): CountAndWriteRound {
  return round.phase === 'writing' && round.written.length > 0 ? { ...round, written: [] } : round;
}

/** Whether anything is written in the way the child is writing now. */
export function hasWriting(round: CountAndWriteRound): boolean {
  return round.mode === 'pad' ? round.strokes.length > 0 : round.written.length > 0;
}

/**
 * Whether the track's target shows its numeral (L2-004 #1): once something is written, and
 * when the round is done. Until then it shows "?".
 */
export function targetShown(round: CountAndWriteRound): boolean {
  return round.phase === 'right' || round.phase === 'modelled' || hasWriting(round);
}

/** What Check did: the round after it and what follows, or null when there was nothing to check. */
export interface CountAndWriteCheck {
  readonly round: CountAndWriteRound;
  readonly outcome: AnswerOutcome | null;
}

/**
 * Check what is written (L2-004, L2-026). On the pad the strokes are read by the forgiving
 * `recogniseNumeral`; on the keys the digits must be the target's. Right ends the round. A
 * wrong one is a chance to try again: on the pad the strokes clear and the child writes again,
 * on the keys the boxes clear and Pibbo shows the right touches (`hinting`). The third wrong
 * one is modelled. Nothing counted is taken away.
 */
export function checkNumeral(round: CountAndWriteRound): CountAndWriteCheck {
  if (round.phase !== 'writing' || !hasWriting(round)) return { round, outcome: null };
  const right =
    round.mode === 'pad'
      ? recogniseNumeral(round.strokes, round.target)
      : round.written.join('') === String(round.target);
  const outcome = answerOutcome(round.wrong, right);
  if (outcome === 'right') return { round: { ...round, phase: 'right' }, outcome };
  const wrong = round.wrong + 1;
  if (outcome === 'model') {
    return {
      round: { ...round, phase: 'modelled', wrong, strokes: [], written: digitsOf(round.target) },
      outcome,
    };
  }
  return round.mode === 'pad'
    ? { round: { ...round, wrong, strokes: [] }, outcome }
    : { round: { ...round, phase: 'hinting', wrong, written: [] }, outcome };
}

/** Pibbo has shown the right touches; the child writes again. */
export function hintDone(round: CountAndWriteRound): CountAndWriteRound {
  return round.phase === 'hinting' ? { ...round, phase: 'writing' } : round;
}
