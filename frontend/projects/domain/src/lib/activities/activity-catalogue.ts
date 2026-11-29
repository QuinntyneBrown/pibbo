import type { ActivityCatalogue } from '@pibbo/api';

/**
 * The check game's own picture on Home (L2-024 #4): its name, the recording that speaks it
 * and the lazy route it opens. It is in neither group.
 */
export const CHECK_GAME_CARD = {
  name: 'What do I know?',
  recording: '/recordings/home/check-game.wav',
  path: '/check',
} as const;

/**
 * What Home offers. Only activities that exist are listed; each journey that builds an
 * activity adds it here (ADR 0006). The order is the cast of the mock, not a rule.
 */
export const ACTIVITY_CATALOGUE: ActivityCatalogue = {
  groups: [
    // The subject tabs (ADR 0044): the recordings keep their paths and say "Counting", "Reading".
    { id: 'count', name: 'Counting', glyph: '1 2 3', recording: '/recordings/home/count.wav' },
    { id: 'read', name: 'Reading', glyph: 'a b c', recording: '/recordings/home/read.wav' },
  ],
  // Which activities sit under which heading, and in what order, is the mock's cast (ADR 0044).
  headings: [
    {
      id: 'counting',
      group: 'count',
      name: 'Counting',
      glyph: '•••',
      recording: '/recordings/home/headings/counting.wav',
    },
    {
      id: 'numbers',
      group: 'count',
      name: 'Numbers',
      glyph: '10',
      recording: '/recordings/home/headings/numbers.wav',
    },
    {
      id: 'letters',
      group: 'read',
      name: 'Letters',
      glyph: 'a B',
      recording: '/recordings/home/headings/letters.wav',
    },
    {
      id: 'sounds-into-words',
      group: 'read',
      name: 'Sounds into words',
      glyph: 's·u·n',
      recording: '/recordings/home/headings/sounds-into-words.wav',
    },
    {
      id: 'words-and-sentences',
      group: 'read',
      name: 'Words and sentences',
      glyph: 'I see',
      recording: '/recordings/home/headings/words-and-sentences.wav',
    },
  ],
  activities: [
    {
      id: 'count-the-toys',
      group: 'count',
      heading: 'counting',
      name: 'Count the toys',
      glyph: '1 2 3',
      recording: '/recordings/home/count-the-toys.wav',
      path: '/count/toys',
    },
    {
      id: 'count-and-write',
      group: 'count',
      heading: 'counting',
      name: 'Count and write',
      glyph: '14',
      recording: '/recordings/home/count-and-write.wav',
      path: '/count/write',
    },
    {
      id: 'which-is-bigger',
      group: 'count',
      heading: 'numbers',
      name: 'Which is bigger?',
      glyph: '7 4',
      recording: '/recordings/home/which-is-bigger.wav',
      path: '/count/compare',
    },
    {
      id: 'rocket-countdown',
      group: 'count',
      heading: 'numbers',
      name: 'Rocket countdown',
      glyph: '3 2 1',
      recording: '/recordings/home/rocket-countdown.wav',
      path: '/count/countdown',
    },
    {
      id: 'skip-count',
      group: 'count',
      heading: 'counting',
      name: 'Skip-count',
      glyph: '2 4 6',
      recording: '/recordings/home/skip-count.wav',
      path: '/count/skip',
    },
    {
      id: 'add-together',
      group: 'count',
      heading: 'numbers',
      name: 'Add together',
      glyph: '3+4',
      recording: '/recordings/home/add-together.wav',
      path: '/count/add',
    },
    {
      id: 'counting-dance',
      group: 'count',
      heading: 'counting',
      name: 'Counting dance',
      glyph: '♪ 1 2',
      recording: '/recordings/home/counting-dance.wav',
      path: '/count/dance',
    },
    {
      id: 'sound-it-out',
      group: 'read',
      heading: 'sounds-into-words',
      name: 'Sound it out',
      glyph: 'map',
      recording: '/recordings/home/sound-it-out.wav',
      path: '/read/sound-out',
    },
    {
      id: 'letter-sounds',
      group: 'read',
      heading: 'letters',
      name: 'Letter sounds',
      glyph: 'm s t',
      recording: '/recordings/home/letter-sounds.wav',
      path: '/read/letter-sounds',
    },
    {
      id: 'big-and-small-letters',
      group: 'read',
      heading: 'letters',
      name: 'Big and small letters',
      glyph: 'B b',
      recording: '/recordings/home/big-and-small-letters.wav',
      path: '/read/letter-forms',
    },
    {
      id: 'spell-by-sound',
      group: 'read',
      heading: 'sounds-into-words',
      name: 'Spell by sound',
      glyph: 's u _',
      recording: '/recordings/home/spell-by-sound.wav',
      path: '/read/spell',
    },
    {
      id: 'words-and-pictures',
      group: 'read',
      heading: 'words-and-sentences',
      name: 'Words and pictures',
      glyph: 'boat',
      recording: '/recordings/home/words-and-pictures.wav',
      path: '/read/word-pictures',
    },
    {
      id: 'spot-the-word',
      group: 'read',
      heading: 'words-and-sentences',
      name: 'Spot the word',
      glyph: 'the',
      recording: '/recordings/home/spot-the-word.wav',
      path: '/read/sight-words',
    },
    {
      id: 'rhyme-time',
      group: 'read',
      heading: 'words-and-sentences',
      name: 'Rhyme time',
      glyph: 'cat hat',
      recording: '/recordings/home/rhyme-time.wav',
      path: '/read/rhymes',
    },
    {
      id: 'build-a-sentence',
      group: 'read',
      heading: 'words-and-sentences',
      name: 'Build a sentence',
      glyph: 'the cat',
      recording: '/recordings/home/build-a-sentence.wav',
      path: '/read/sentence',
    },
  ],
};
