/** Where the child's name a grown-up set is kept, on this device only (L2-041, ADR 0041). */
export const CHILD_NAME_KEY = 'name';

/** The most characters a name may have, once trimmed. */
export const CHILD_NAME_MOST = 20;

/** Letters of any script with their marks, joined by single spaces, hyphens or apostrophes. */
const NAME = /^\p{L}\p{M}*(?:[\p{L}\p{M}]|[ \-'’](?=\p{L}))*$/u;

/**
 * The child's name, checked: trimmed, with single spaces, of letters, spaces, hyphens and
 * apostrophes only, and at most 20 characters. Anything else, a stored value that is missing or
 * damaged included, is no name (`null`).
 */
export function childName(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const name = value.trim().replace(/ {2,}/g, ' ');
  if (Array.from(name).length > CHILD_NAME_MOST) return null;
  return NAME.test(name) ? name : null;
}

/** The name's first letter, in upper case, for the child pill. */
export function nameInitial(name: string): string {
  return (name.match(/\p{L}\p{M}*/u)?.[0] ?? '').toLocaleUpperCase();
}

/**
 * A line ending with the name, before its last mark: "Look what you can do, Maya!". With no
 * name the line is as it was. The name is shown only; the line's recording never says it.
 */
export function withName(line: string, name: string | null): string {
  if (!name) return line;
  const mark = /[!.?]$/.exec(line)?.[0] ?? '';
  return `${line.slice(0, line.length - mark.length)}, ${name}${mark}`;
}
