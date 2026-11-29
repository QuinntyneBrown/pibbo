import type { PadPoint, Stroke } from '@pibbo/api';
import { digitOutlines } from './numeral-glyphs';

/** Outline and ink are compared as points this far apart along each line, in pad units. */
export const SAMPLE_STEP = 3;
/** An outline point is covered when some ink lies within this distance (about a seventh of a digit's height). */
export const COVER_DISTANCE = 12;
/** Ink is near the numeral when it lies within this distance of the outline. */
export const NEAR_DISTANCE = 18;
/** Each digit must have at least this share of its outline covered. */
export const COVER_SHARE = 0.75;
/** At least this share of the ink must be near the outline: a scribble is not a numeral. */
export const NEAR_SHARE = 0.6;

/**
 * Whether `strokes` write `target` (L2-004, ADR 0045): a forgiving tracing check. The outline
 * the pad shows and the ink are both resampled every `SAMPLE_STEP` units; the numeral is
 * written when every digit is mostly covered by ink and most of the ink is near the outline.
 * The order, direction and number of strokes do not matter, nor does a wobble or a small
 * offset. Pure: it reads only the points and the target.
 */
export function recogniseNumeral(strokes: readonly Stroke[], target: number): boolean {
  const ink = strokes.flatMap(resample);
  if (ink.length === 0) return false;
  const digits = digitOutlines(target).map((lines) => lines.flatMap(resample));
  const covered = digits.every(
    (outline) => share(outline, (p) => nearest(p, ink) <= COVER_DISTANCE) >= COVER_SHARE,
  );
  if (!covered) return false;
  const outline = digits.flat();
  return share(ink, (p) => nearest(p, outline) <= NEAR_DISTANCE) >= NEAR_SHARE;
}

/** The points of a line every `SAMPLE_STEP` units, ends included; a dot is itself. */
export function resample(line: Stroke): PadPoint[] {
  if (line.length === 0) return [];
  const points: PadPoint[] = [line[0]!];
  for (let i = 1; i < line.length; i++) {
    const a = line[i - 1]!;
    const b = line[i]!;
    const steps = Math.ceil(Math.hypot(b.x - a.x, b.y - a.y) / SAMPLE_STEP);
    for (let s = 1; s <= steps; s++) {
      points.push({ x: a.x + ((b.x - a.x) * s) / steps, y: a.y + ((b.y - a.y) * s) / steps });
    }
  }
  return points;
}

function nearest(p: PadPoint, among: readonly PadPoint[]): number {
  let best = Infinity;
  for (const q of among) best = Math.min(best, Math.hypot(p.x - q.x, p.y - q.y));
  return best;
}

function share(points: readonly PadPoint[], test: (p: PadPoint) => boolean): number {
  return points.length === 0 ? 0 : points.filter(test).length / points.length;
}
