import { TAGLINE_KEY, TAGLINE_MOST, USUAL_TAGLINE, tagline } from './tagline';

describe('tagline', () => {
  it('is kept under its own key, with the usual line the mock draws', () => {
    expect(TAGLINE_KEY).toBe('tagline');
    expect(USUAL_TAGLINE).toBe('Little steps in reading and counting.');
    expect(tagline(USUAL_TAGLINE)).toBe(USUAL_TAGLINE);
  });

  it('keeps letters, numbers, punctuation and spaces, trimmed and with single spaces', () => {
    expect(tagline('  Counting and sounds,   one step at a time. ')).toBe(
      'Counting and sounds, one step at a time.',
    );
    expect(tagline('Count to 20 — then sing!')).toBe('Count to 20 — then sing!');
    expect(tagline('“Let’s read,” said Pibbo.')).toBe('“Let’s read,” said Pibbo.');
    expect(tagline('Lire et compter, pas à pas.')).toBe('Lire et compter, pas à pas.');
    expect(tagline('一步一步')).toBe('一步一步');
  });

  it('keeps at most 60 characters, counted as a person sees them', () => {
    expect(TAGLINE_MOST).toBe(60);
    expect(tagline('a'.repeat(60))).toBe('a'.repeat(60));
    expect(tagline('a'.repeat(61))).toBeNull();
  });

  it('counts anything else as none: empty, pictures, markup symbols, line breaks, non-strings', () => {
    for (const value of [
      '',
      '   ',
      'Count with me! 🎉',
      '<b>Pibbo</b>',
      '1 + 1 = 2',
      'Little\nsteps',
      'Tab\there',
      null,
      undefined,
      42,
      ['Pibbo'],
      { text: 'Pibbo' },
    ]) {
      expect(tagline(value)).toBeNull();
    }
  });
});
