import type { Instruction } from '@pibbo/api';

/**
 * The content of Count and write to 20: data, not rules. A round's target is one of `numbers`,
 * 2 to 20 as in the prototype (ADR 0045); which numbers Count covers beyond that, and in what
 * order, is not decided. Where words end in a number ("Count along! Tap 7."), the recording
 * says the words and the number's own recording follows.
 */
export const COUNT_AND_WRITE = {
  numbers: Array.from({ length: 19 }, (_, i) => i + 2) as readonly number[],
  roundsPerPlay: 5,
  count: {
    text: 'Count along! Tap',
    recording: '/recordings/count/count-along.wav',
    picture: 'tap',
  } satisfies Instruction,
  write: {
    text: 'What comes next? Write',
    recording: '/recordings/count/what-comes-next.wav',
    picture: 'ask',
  } satisfies Instruction,
  praise: { text: 'Lovely writing.', recording: '/recordings/count/lovely-writing.wav' },
  retry: {
    text: 'Try again. Follow the dots.',
    recording: '/recordings/count/follow-the-dots.wav',
  },
  hint: { text: 'Watch me write it.', recording: '/recordings/count/watch-me.wav' },
  model: { text: 'This is', recording: '/recordings/count/this-is.wav' },
} as const;
