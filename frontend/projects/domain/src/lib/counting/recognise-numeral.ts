import type { PadPoint, Stroke } from '@pibbo/api';
import { digitOutlines } from './numeral-glyphs';

/** Outline and ink are compared as points this far apart along each line, in pad units. */
export const SAMPLE_STEP = 3;
/** An outline point is covered when some ink lies within this distance (a tenth of a digit's height). */
export const COVER_DISTANCE = 8;
/** Ink is near the numeral when it lies within this distance of the outline. */
export const NEAR_DISTANCE = 12;
/** Each digit must have at least this share of its outline covered. */
export const COVER_SHARE = 0.85;
/** At least this share of the ink must be near the outline: a scribble is not a numeral. */
export const NEAR_SHARE = 0.6;
/** Ink shorter than this is not moved or sized to the outline: a dot is not a numeral. */
export const SMALLEST_HEIGHT = 10;

/**
 * Whether `strokes` write `target` (L2-004, ADR 0045): a forgiving check of the numeral's
 * shape. The ink is first moved and sized, keeping its proportions, so its box is centred on
 * the outline's and as tall, so a numeral written beside the dots, or a little small or large,
 * counts. The outline and the ink are then resampled every `SAMPLE_STEP` units; the numeral
 * is written when every digit is mostly covered by ink and most of the ink is near the
 * outline. The order, direction and number of strokes do not matter, nor does a wobble. Pure:
 * it reads only the points and the target.
 */
export function recogniseNumeral(strokes: readonly Stroke[], target: number): boolean {
  const lines = digitOutlines(target);
  const raw = strokes.flatMap(resample);
  if (raw.length === 0) return false;
  const ink = fitTo(raw, lines.flat(2));
  const digits = lines.map((digit) => digit.flatMap(resample));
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

interface Box {
  readonly left: number;
  readonly top: number;
  readonly right: number;
  readonly bottom: number;
}

function boxOf(points: readonly PadPoint[]): Box {
  const xs = points.map((p) => p.x);
  const ys = points.map((p) => p.y);
  return {
    left: Math.min(...xs),
    top: Math.min(...ys),
    right: Math.max(...xs),
    bottom: Math.max(...ys),
  };
}

/** `ink` moved and sized, keeping its proportions, onto the box of `outline`. */
function fitTo(ink: readonly PadPoint[], outline: readonly PadPoint[]): readonly PadPoint[] {
  const from = boxOf(ink);
  const height = from.bottom - from.top;
  if (height < SMALLEST_HEIGHT) return ink;
  const to = boxOf(outline);
  const scale = (to.bottom - to.top) / height;
  const cx = (from.left + from.right) / 2;
  const cy = (from.top + from.bottom) / 2;
  const tx = (to.left + to.right) / 2;
  const ty = (to.top + to.bottom) / 2;
  return ink.map((p) => ({ x: tx + (p.x - cx) * scale, y: ty + (p.y - cy) * scale }));
}

function nearest(p: PadPoint, among: readonly PadPoint[]): number {
  let best = Infinity;
  for (const q of among) best = Math.min(best, Math.hypot(p.x - q.x, p.y - q.y));
  return best;
}

function share(points: readonly PadPoint[], test: (p: PadPoint) => boolean): number {
  return points.length === 0 ? 0 : points.filter(test).length / points.length;
}
