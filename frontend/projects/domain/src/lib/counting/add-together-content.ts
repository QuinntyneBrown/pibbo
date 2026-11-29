import type { Instruction } from '@pibbo/api';
import { COUNT_THE_TOYS } from './count-the-toys-content';

/** The two players, who add at once: shown by a symbol and colour (L2-008, ADR 0013, ADR 0042). */
export type Player = 'star' | 'moon';

/** What a recording says, and the recording. */
interface Line {
  readonly text: string;
  readonly recording: string;
}

/**
 * The content of Add together: data, not rules. Each set holds 1 to 5 things (`L2-008`); the
 * thing is the mock's duck. Five rounds make one play (ADR 0013).
 */
export const ADD_TOGETHER = {
  most: 5,
  roundsPerPlay: 5,
  thing: COUNT_THE_TOYS.toys[1],
  /** Both players add at once, each with their own + and − (ADR 0042). */
  adding: {
    text: 'Star and Moon, add ducks to the pond.',
    recording: '/recordings/count/star-and-moon-add-ducks.wav',
    picture: 'tap',
  } satisfies Instruction,
  ask: {
    text: 'How many altogether?',
    recording: '/recordings/count/how-many-altogether.wav',
    picture: 'ask',
  } satisfies Instruction,
  retry: {
    text: 'Count all the ducks together, one by one.',
    recording: '/recordings/count/count-all-the-ducks.wav',
  } satisfies Line,
  and: { text: 'and', recording: '/recordings/count/and.wav' } satisfies Line,
  make: { text: 'make', recording: '/recordings/count/make.wav' } satisfies Line,
  teamwork: {
    text: 'Great teamwork.',
    recording: '/recordings/count/great-teamwork.wav',
  } satisfies Line,
} as const;
