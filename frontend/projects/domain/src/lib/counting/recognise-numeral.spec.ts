import type { Stroke } from '@pibbo/api';
import { numeralOutline, digitOutlines, DIGIT_GLYPHS } from './numeral-glyphs';
import { recogniseNumeral, resample } from './recognise-numeral';

const shift = (strokes: readonly Stroke[], dx: number, dy: number): Stroke[] =>
  strokes.map((s) => s.map((p) => ({ x: p.x + dx, y: p.y + dy })));

/** A hand's wobble: every point pushed up to `amp` units off the line, deterministically. */
const wobble = (strokes: readonly Stroke[], amp: number): Stroke[] => {
  let k = 0;
  return strokes.map((s) =>
    resample(s).map((p) => {
      k += 1;
      return { x: p.x + amp * Math.sin(k * 0.9), y: p.y + amp * Math.cos(k * 0.7) };
    }),
  );
};

const scale = (strokes: readonly Stroke[], by: number): Stroke[] =>
  strokes.map((s) => s.map((p) => ({ x: 100 + (p.x - 100) * by, y: 60 + (p.y - 60) * by })));

describe('numeralOutline', () => {
  it('lays a numeral out in boxes centred on the pad, standing on the baseline, 80 units tall', () => {
    const points = numeralOutline(14).flat();
    const xs = points.map((p) => p.x);
    const ys = points.map((p) => p.y);
    expect(Math.min(...ys)).toBe(20);
    expect(Math.max(...ys)).toBe(100);
    expect(Math.min(...xs)).toBeGreaterThanOrEqual(30);
    expect(Math.max(...xs)).toBeLessThanOrEqual(170);
    const seven = numeralOutline(7)
      .flat()
      .map((p) => p.x);
    expect(Math.min(...seven)).toBeGreaterThanOrEqual(75);
    expect(Math.max(...seven)).toBeLessThanOrEqual(125);
  });

  it('has a glyph for every digit and refuses a number it cannot draw', () => {
    for (let d = 0; d <= 9; d++) expect(DIGIT_GLYPHS[d]!.length).toBeGreaterThan(0);
    expect(digitOutlines(7).length).toBe(1);
    expect(digitOutlines(20).length).toBe(2);
    expect(() => numeralOutline(100)).toThrowError(RangeError);
    expect(() => numeralOutline(-1)).toThrowError(RangeError);
  });
});

describe('recogniseNumeral (L2-004 #7)', () => {
  const fourteen = numeralOutline(14);

  it('accepts the target traced on its own outline, for every target 2 to 20', () => {
    for (let n = 2; n <= 20; n++) expect(recogniseNumeral(numeralOutline(n), n)).toBe(true);
  });

  it('accepts a trace a little off the dots', () => {
    expect(recogniseNumeral(shift(fourteen, 6, -5), 14)).toBe(true);
    expect(recogniseNumeral(shift(fourteen, -8, 4), 14)).toBe(true);
  });

  it('accepts a wobbly trace', () => {
    expect(recogniseNumeral(wobble(fourteen, 5), 14)).toBe(true);
    expect(recogniseNumeral(wobble(numeralOutline(8), 5), 8)).toBe(true);
    for (let n = 2; n <= 20; n++)
      expect(recogniseNumeral(wobble(numeralOutline(n), 7), n)).toBe(true);
  });

  it('accepts a numeral written a little small or a little large', () => {
    expect(recogniseNumeral(scale(fourteen, 0.85), 14)).toBe(true);
    expect(recogniseNumeral(scale(fourteen, 1.12), 14)).toBe(true);
  });

  it('accepts a numeral written beside the dots, or much smaller', () => {
    expect(recogniseNumeral(shift(fourteen, 30, 0), 14)).toBe(true);
    expect(recogniseNumeral(scale(numeralOutline(5), 0.5), 5)).toBe(true);
  });

  it('accepts strokes in any order, in either direction, and in any number of pieces', () => {
    const reversed = [...fourteen].reverse().map((s) => [...s].reverse());
    expect(recogniseNumeral(reversed, 14)).toBe(true);
    const pieces = fourteen.flatMap((s) => {
      const points = resample(s);
      const half = Math.floor(points.length / 2);
      return [points.slice(0, half), points.slice(half)];
    });
    expect(recogniseNumeral(pieces, 14)).toBe(true);
  });

  it('refuses no strokes, and strokes with no points', () => {
    expect(recogniseNumeral([], 14)).toBe(false);
    expect(recogniseNumeral([[]], 14)).toBe(false);
  });

  it('refuses a stray dot', () => {
    expect(recogniseNumeral([[{ x: 70, y: 60 }]], 14)).toBe(false);
  });

  it('refuses a scribble over the whole pad', () => {
    const zigzag: Stroke = Array.from({ length: 11 }, (_, i) => ({
      x: 10 + i * 18,
      y: i % 2 ? 110 : 10,
    }));
    expect(recogniseNumeral([zigzag], 14)).toBe(false);
  });

  it('refuses a scribble that covers the numeral with ink everywhere', () => {
    const fill: Stroke[] = Array.from({ length: 12 }, (_, row) =>
      Array.from({ length: 2 }, (_, i) => ({ x: i ? 195 : 5, y: 5 + row * 10 })),
    );
    expect(recogniseNumeral([...fill, ...fourteen], 14)).toBe(false);
  });

  it('refuses part of the numeral: only the 1 of 14, or only the 4', () => {
    const [one, ...four] = fourteen;
    expect(recogniseNumeral([one!], 14)).toBe(false);
    expect(recogniseNumeral(four, 14)).toBe(false);
  });

  it('refuses another numeral in the same place', () => {
    expect(recogniseNumeral(numeralOutline(11), 14)).toBe(false);
    expect(recogniseNumeral(numeralOutline(17), 14)).toBe(false);
    expect(recogniseNumeral(numeralOutline(7), 4)).toBe(false);
    expect(recogniseNumeral(numeralOutline(1), 8)).toBe(false);
    expect(recogniseNumeral(numeralOutline(6), 9)).toBe(false);
    expect(recogniseNumeral(numeralOutline(3), 8)).toBe(false);
    expect(recogniseNumeral(numeralOutline(5), 6)).toBe(false);
    expect(recogniseNumeral(numeralOutline(2), 3)).toBe(false);
  });
});
