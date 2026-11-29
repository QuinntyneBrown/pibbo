import type { Instruction, Sound, Word, WordTheme } from '@pibbo/api';
import data from './sound-out-content.json';
import { SOUND_OUT, resolveWord, type WordData } from './sound-out-content';

/**
 * The content of Words and pictures: data, not rules, in the same file as Sound it out and
 * naming its words, checked before every build by `tools/content/check-content.mjs`. The themes
 * are the ones the repository owner chose, "by the sea" and "dress-up box" (ADR 0035); further
 * themes and words are not decided (ADR 0023).
 */
export interface WordPicturesContent {
  readonly roundsPerPlay: number;
  readonly themes: readonly WordTheme[];
}

/**
 * The data file's shape: a theme names its words by their spelling, from Sound it out's words or
 * from the activity's own `words`, which do not join Sound it out (ADR 0035 #5).
 */
export interface WordPicturesData {
  readonly sounds: Readonly<Record<string, Sound>>;
  readonly wordPictures: {
    readonly roundsPerPlay: number;
    readonly words?: readonly WordData[];
    readonly themes: readonly {
      readonly name: string;
      readonly words: readonly string[];
      readonly instruction: Instruction;
      readonly praise: WordTheme['praise'];
    }[];
  };
}

/**
 * Resolves each theme's words among `words` and the activity's own words. Throws on a word that
 * is in neither, or on an own word's sound that is not recorded.
 */
export function wordPicturesContent(
  raw: WordPicturesData,
  shared: readonly Word[],
): WordPicturesContent {
  const own = (raw.wordPictures.words ?? []).map((w) => resolveWord(w, raw.sounds));
  const words = [...shared, ...own];
  return {
    roundsPerPlay: raw.wordPictures.roundsPerPlay,
    themes: raw.wordPictures.themes.map((t) => ({
      ...t,
      words: t.words.map((name) => {
        const word = words.find((w) => w.word === name);
        if (!word) throw new Error(`theme "${t.name}" uses "${name}", which is not a word`);
        return word;
      }),
    })),
  };
}

export const WORD_PICTURES: WordPicturesContent = wordPicturesContent(
  data as WordPicturesData,
  SOUND_OUT.words,
);
