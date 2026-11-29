/** Where the brand sheet's tagline a grown-up set is kept, on this device only (L2-044, ADR 0046). */
export const TAGLINE_KEY = 'tagline';

/** The line under the wordmark when no other is kept, as docs/mocks/pages/brand draws it. */
export const USUAL_TAGLINE = 'Little steps in reading and counting.';

/** The most characters a tagline may have, once trimmed. */
export const TAGLINE_MOST = 60;

/** Letters with their marks, numbers, punctuation and plain spaces; no symbol, picture or break. */
const TAGLINE = /^[\p{L}\p{M}\p{N}\p{P} ]+$/u;

/**
 * The brand sheet's tagline, checked: trimmed, with single spaces, of letters, numbers,
 * punctuation and spaces only, and at most 60 characters. Anything else, a stored value that is
 * missing or damaged included, is none (`null`), and the sheet shows the usual line.
 */
export function tagline(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const line = value.trim().replace(/ {2,}/g, ' ');
  if (line === '' || Array.from(line).length > TAGLINE_MOST) return null;
  return TAGLINE.test(line) ? line : null;
}
