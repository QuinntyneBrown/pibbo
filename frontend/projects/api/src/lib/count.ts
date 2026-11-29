/** One thing a child counts in a Count round. */
export interface Thing {
  /** Where it sits: one of the rug's ten fixed spots (0 to 9) in Count the toys. No two share one. */
  readonly cell: number;
  /** Its name, as an accessible name says it ("teddy"). */
  readonly name: string;
  /** Its picture, a path on Pibbo's own origin. */
  readonly picture: string;
}

/**
 * The write pad's own space in Count and write (ADR 0045): 200 units across and 120 down, y
 * down, the baseline at 100. Strokes are kept in these units whatever size the pad is drawn.
 */
export const WRITE_PAD: WritePadSpace = { width: 200, height: 120, baseline: 100 };

/** The size of the write pad's own space and where its baseline is, in its units. */
export interface WritePadSpace {
  readonly width: number;
  readonly height: number;
  readonly baseline: number;
}

/** One point of a stroke, in write pad units. */
export interface PadPoint {
  readonly x: number;
  readonly y: number;
}

/** What one finger (or the mouse) drew from touching down to lifting, in order. */
export type Stroke = readonly PadPoint[];
