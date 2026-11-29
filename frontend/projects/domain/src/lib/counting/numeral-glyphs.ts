import { WRITE_PAD, type PadPoint, type Stroke } from '@pibbo/api';

/** A digit is drawn in a box this wide and tall, y down, its foot on the baseline. */
export const DIGIT_WIDTH = 50;
export const DIGIT_HEIGHT = 80;
/** The space between the two digits of a numeral. */
export const DIGIT_GAP = 20;

type Line = readonly (readonly [number, number])[];

/** An ellipse as a closed line of `n` segments, starting at `start` degrees (-90 is the top). */
function ellipse(cx: number, cy: number, rx: number, ry: number, start = -90, n = 24): Line {
  return Array.from({ length: n + 1 }, (_, i) => {
    const a = ((start + (360 * i) / n) * Math.PI) / 180;
    return [cx + rx * Math.cos(a), cy + ry * Math.sin(a)] as const;
  });
}

/**
 * Each digit as a child writes it, as lines in its 50 x 80 box (ADR 0045): data, not rules.
 * The pad draws these dotted and `recogniseNumeral` reads the same lines, so what is shown is
 * what is checked. 1 has its flag, so it is never an l or an I.
 */
export const DIGIT_GLYPHS: Readonly<Record<number, readonly Line[]>> = {
  0: [ellipse(25, 40, 22, 39)],
  1: [
    [
      [12, 18],
      [30, 0],
      [30, 80],
    ],
  ],
  2: [
    [
      [4, 22],
      [8, 10],
      [18, 2],
      [30, 1],
      [41, 7],
      [46, 18],
      [44, 30],
      [36, 42],
      [2, 80],
      [48, 80],
    ],
  ],
  3: [
    [
      [4, 10],
      [14, 2],
      [30, 1],
      [42, 8],
      [44, 22],
      [36, 34],
      [20, 38],
      [36, 42],
      [46, 54],
      [45, 68],
      [36, 78],
      [20, 80],
      [4, 72],
    ],
  ],
  4: [
    [
      [30, 0],
      [4, 52],
      [48, 52],
    ],
    [
      [36, 28],
      [36, 80],
    ],
  ],
  5: [
    [
      [44, 2],
      [8, 2],
      [6, 36],
      [20, 30],
      [34, 31],
      [45, 42],
      [47, 58],
      [39, 73],
      [23, 80],
      [4, 74],
    ],
  ],
  6: [
    [
      [42, 6],
      [30, 0],
      [16, 6],
      [6, 24],
      [3, 48],
      [6, 66],
      [16, 78],
      [28, 80],
      [40, 74],
      [46, 60],
      [44, 48],
      [34, 40],
      [22, 40],
      [10, 46],
      [4, 56],
    ],
  ],
  7: [
    [
      [2, 2],
      [48, 2],
      [18, 80],
    ],
  ],
  8: [ellipse(25, 19, 17, 19), ellipse(25, 59, 21, 21)],
  9: [
    ellipse(24, 21, 20, 21, 0),
    [
      [44, 21],
      [42, 80],
    ],
  ],
};

/** The digits of `n` (0 to 99), each as its strokes in pad units, laid out centred on the baseline. */
export function digitOutlines(n: number): Stroke[][] {
  if (!Number.isInteger(n) || n < 0 || n > 99) throw new RangeError(`cannot draw ${n}`);
  const digits = String(n).split('').map(Number);
  const total = digits.length * DIGIT_WIDTH + (digits.length - 1) * DIGIT_GAP;
  const left = (WRITE_PAD.width - total) / 2;
  const top = WRITE_PAD.baseline - DIGIT_HEIGHT;
  return digits.map((digit, i) => {
    const x0 = left + i * (DIGIT_WIDTH + DIGIT_GAP);
    return DIGIT_GLYPHS[digit]!.map((line) =>
      line.map(([x, y]): PadPoint => ({ x: round(x0 + x), y: round(top + y) })),
    );
  });
}

/** The numeral `n` as the pad shows it dotted: every stroke of every digit, in pad units. */
export function numeralOutline(n: number): Stroke[] {
  return digitOutlines(n).flat();
}

function round(v: number): number {
  return Math.round(v * 10) / 10;
}
