import type { CheckQuestion } from '@pibbo/api';

/**
 * Choosing; then answered right or wrong. Either is over: a question is answered once, and a
 * wrong answer moves on (`L2-023` #2, ADR 0039).
 */
export type CheckPhase = 'choosing' | 'right' | 'wrong';

/** One question being answered. A round is never changed: each step gives the next one. */
export interface CheckRound {
  readonly phase: CheckPhase;
  /** The id of the choice made, if any. */
  readonly chosen: string | null;
}

export function startCheckRound(): CheckRound {
  return { phase: 'choosing', chosen: null };
}

/** Chooses `id`. Only while choosing, so a stray touch changes nothing afterwards. */
export function chooseAnswer(round: CheckRound, id: string): CheckRound {
  return round.phase === 'choosing' ? { ...round, chosen: id } : round;
}

/** Whether Check takes a touch. */
export function canCheckChoice(round: CheckRound): boolean {
  return round.phase === 'choosing' && round.chosen !== null;
}

/** Checks the choice made: right or wrong, and the question is over either way. */
export function checkQuestionRound(
  round: CheckRound,
  question: Pick<CheckQuestion, 'answer'>,
): CheckRound {
  if (!canCheckChoice(round)) return round;
  return { ...round, phase: round.chosen === question.answer ? 'right' : 'wrong' };
}

/** Whether the question is finished, so the way on is Next. */
export function isCheckOver(round: CheckRound): boolean {
  return round.phase !== 'choosing';
}
