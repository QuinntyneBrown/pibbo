import type { Instruction } from '@pibbo/api';
import data from './counting-dance-content.json';

/** How fast the beat goes: the mock's Slow and Fast. */
export type DanceSpeed = 'slow' | 'fast';

/** The last number a dance says and the length of a beat at each speed (ADR 0014, ADR 0036). */
export interface DanceContent {
  readonly last: number;
  readonly beatMs: Readonly<Record<DanceSpeed, number>>;
}

/** Counting dance's content as `counting-dance-content.json` holds it. */
export interface CountingDanceContent extends DanceContent {
  readonly roundsPerPlay: number;
  readonly ask: Instruction;
  /** "You danced all the way to", spoken and shown before the last number. */
  readonly allTheWay: { readonly text: string; readonly recording: string };
}

/**
 * The recording of one beat: the number said over that beat of the rhythm. One recording a
 * beat, so music and number are one sound and never pile up (ADR 0014 #2).
 */
export function beatRecording(n: number): string {
  return `/recordings/dance/${n}.wav`;
}

/** Every beat's recording, 1 to the last, in order: what a dance can play (ADR 0036 #2). */
export function danceRecordings(content: DanceContent): string[] {
  return Array.from({ length: content.last }, (_, i) => beatRecording(i + 1));
}

/**
 * The content of Counting dance: data, not rules, checked before every build by
 * `tools/content/check-content.mjs`. 1 to 20 (ADR 0036), Slow 900 ms and Fast 600 ms a beat
 * (`L2-009`, ADR 0014); one dance makes one play.
 */
export const COUNTING_DANCE: CountingDanceContent = data as CountingDanceContent;
