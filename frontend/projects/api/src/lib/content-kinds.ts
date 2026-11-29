// Generated from backend/content/kinds by tools/content-api/generate-kinds.mjs. Do not edit:
// change the kind, and run the generator. The build fails if this drifts.
//
// Each type is a content document as the content API serves it: every embedded reference is
// the entry it names.

/** A word tile: the word as drawn, and the recording that says it */
export interface BuildASentenceTile {
  /** The word as drawn. One word, with its capital letter or full stop when the sentence has one there. */
  readonly text: string;
  /** The word alone */
  readonly recording: string;
}

/** An instruction: shown, spoken, and drawn as a tap or a question */
export interface ContentInstruction {
  readonly text: string;
  readonly recording: string;
  readonly picture: 'tap' | 'ask';
}

/** A line: what is shown, and the recording that says it */
export interface ContentLine {
  readonly text: string;
  readonly recording: string;
}

/** What is spoken, in order: a recording, or the recording of whatever fills a slot */
export type ContentSay = readonly {
  readonly recording?: string;
  readonly slot?: string;
}[];

/** A recording played around other words, with the words it says */
export interface ContentSpoken {
  readonly recording: string;
  readonly text?: string;
}

/** A paragraph for a grown-up. Shown as one paragraph: the parts in order, joined by a space. */
export type InterfaceParagraph = readonly string[];

export interface LexiconSoundsEntry {
  /** The letters on the tile */
  readonly letters: string;
  /** How the sound is written, for a screen reader and a recording that cannot play */
  readonly shown: string;
  /** The sound alone, with no vowel added */
  readonly recording: string;
}

export interface LexiconWordsEntry {
  /** Its sounds, in order */
  readonly sounds?: readonly LexiconSoundsEntry[];
  /** A longer word's syllables, in order */
  readonly syllables?: readonly {
    readonly letters: string;
    readonly sounds: readonly LexiconSoundsEntry[];
    readonly shown: string;
    readonly recording: string;
  }[];
  readonly picture: string;
  readonly recording: string;
  /** For a silent-e word: the word without its e */
  readonly withoutE?: { readonly word: string } & LexiconWordsEntry;
}

export interface ThingsThingsEntry {
  /** One of them */
  readonly name: string;
  /** More than one of them */
  readonly plural?: string;
  readonly picture: string;
}

/** Add together: Two players, a star and a moon, take turns adding things to a pond on one device, then choose the numeral for how many there are altogether. */
export interface AddTogetherContent {
  /** The most things one player may add. Up to 5: the two ponds are drawn for 5 and 5 side by side. Every number up to twice this and one more is said, so each needs a recording in Numbers. */
  readonly most: number;
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The thing the players add. The turn lines and the retry line name it in their words and recordings: change them together. */
  readonly thing: { readonly kind: string } & Pick<ThingsThingsEntry, 'name' | 'picture'>;
  /** Whose turn it is. Said and shown when the player's turn starts. A player is a symbol and a colour, never a name. */
  readonly turns: {
    /** The star's turn */
    readonly star: ContentInstruction;
    /** The moon's turn */
    readonly moon: ContentInstruction;
  };
  /** Asking how many there are altogether */
  readonly ask: ContentInstruction;
  /** After a wrong total. Said after every thing is counted aloud from 1 to the total. */
  readonly retry: ContentLine;
  /** The word between the two sets */
  readonly and: ContentLine;
  /** The word before the total */
  readonly make: ContentLine;
  /** Praise for both players, after the total */
  readonly teamwork: ContentLine;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** When the players choose the right total. {star} and {moon} are how many each player added and {total} how many altogether. */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Big and small letters: Big letters in one column and their small letters in another, in a different order; the child touches a big letter, then its small letter. */
export interface BigAndSmallLettersContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The pairs a round shows. Two to four: a matched pair takes one of four colours, and the screen draws four rows. Every round shows all of them; the big letters in this order, the small ones shuffled. A small letter says its sound, never its name. */
  readonly pairs: readonly {
    /** The big letter. The capital of the small letter's letter, written here: the app never makes a capital itself. */
    readonly big: string;
    /** The small letter: a one-letter sound */
    readonly sound: LexiconSoundsEntry;
  }[];
  /** Asking the child to match the letters */
  readonly instruction: ContentInstruction;
  /** Praise, once every pair is matched */
  readonly praise: ContentLine;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
  };
}

/** Build a sentence: The child touches word tiles to put the words of a short sentence in order on a strip, then checks it. */
export interface BuildASentenceContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The instruction. Shown and said when a round starts, drawn as a question. */
  readonly ask: ContentLine;
  /** Praise. Said after the sentence, and shown after it in quotes, when the strip holds the sentence in order. */
  readonly praise: ContentLine;
  /** After a wrong Check. Shown and said with Try again. */
  readonly hint: ContentLine;
  /** Before the answer. Shown and said before the sentence when Pibbo shows it after the third wrong Check. */
  readonly listen: ContentLine;
  /** The sentences a round draws from. At least two: a round is never the one just played, and the check game offers another sentence's last word. */
  readonly sentences: readonly {
    /** The sentence. Its tiles joined by spaces. */
    readonly text: string;
    /** Its tiles, in order. The first starts with a capital letter and the last ends with a full stop. */
    readonly words: readonly BuildASentenceTile[];
    /** The word that does not belong */
    readonly extra: BuildASentenceTile;
    /** The picture the sentence tells about */
    readonly picture: string;
    /** The picture's text alternative */
    readonly alt: string;
    /** The whole sentence */
    readonly recording: string;
  }[];
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** How the instruction is drawn */
    readonly askPicture: 'tap' | 'ask';
    /** When the strip holds the sentence in order. {sentence} is the sentence. */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When Pibbo shows the answer. {sentence} is the sentence. */
    readonly modelled: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** What Home offers: The groups and the activities a child can choose on Home, in the order they are shown, and the two pictures that are not activities. */
export interface CatalogueContent {
  readonly groups: readonly {
    readonly id: string;
    readonly name: string;
    /** The short text drawn as the picture */
    readonly glyph: string;
    readonly recording: string;
  }[];
  readonly activities: readonly {
    /** The activity's document */
    readonly id: string;
    readonly group: string;
    readonly name: string;
    /** The short text drawn as the picture */
    readonly glyph: string;
    readonly recording: string;
    /** The screen it opens */
    readonly path: string;
  }[];
  /** The check game's picture on Home */
  readonly checkGame: {
    readonly name: string;
    readonly recording: string;
    /** The screen it opens */
    readonly path: string;
  };
  /** More, when a group has more activities than one screen shows */
  readonly more: {
    readonly name: string;
    readonly recording: string;
  };
}

/** The check game: One question for each activity a child has practised: its lines, its hints and how many questions a game asks. */
export interface CheckGameContent {
  /** How many questions one game asks */
  readonly rounds: {
    readonly fewest: number;
    readonly most: number;
  };
  /** What is asked before anything has been practised */
  readonly firstLesson: readonly string[];
  /** How many of each thing */
  readonly howMany: Readonly<Record<string, ContentLine>>;
  readonly wordForPicture: ContentLine;
  readonly rhymesWith: ContentLine;
  readonly comesNext: ContentLine;
  readonly pictureForWord: ContentLine;
  readonly letterForSound: ContentLine;
  readonly smallForBig: ContentLine;
  readonly wordSaid: ContentLine;
  readonly findWord: ContentLine;
  readonly hints: {
    readonly sequence: ContentLine;
    readonly sounds: ContentLine;
    readonly sound: ContentLine;
    readonly shape: ContentLine;
    readonly word: ContentLine;
    readonly words: ContentLine;
  };
  readonly look: ContentLine;
  readonly played: ContentLine;
  /** What each group is called on the last screen */
  readonly subjects: {
    readonly read: string;
    readonly count: string;
  };
  readonly praise: ContentLine;
  readonly answerIs: ContentLine;
}

/** Count and write: The child touches each toy in the ten-frames to count it, then writes the numeral with digit tiles. */
export interface CountAndWriteContent {
  /** How many toys a round may show. Up to 20: two ten-frames hold them, and the digit pad writes two digits. */
  readonly numbers: readonly number[];
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The toys a round draws from */
  readonly toys: readonly ({ readonly kind: string } & Pick<
    ThingsThingsEntry,
    'name' | 'picture'
  >)[];
  /** Asking the child to count the toys */
  readonly count: ContentInstruction;
  /** Praise. Said after the number when the child writes the right numeral. */
  readonly praise: ContentSpoken;
  /** After a wrong numeral. Shown and said, then Pibbo touches each right digit and says it. */
  readonly hint: ContentLine;
  /** The words before the answer. Said before the number when Pibbo shows the answer. */
  readonly model: ContentSpoken;
  /** Asking the child to write the numeral */
  readonly write: ContentInstruction;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** When the child writes the right numeral */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When Pibbo shows the answer */
    readonly modelled: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Count the toys: The child touches each toy on the rug to count it, then chooses the numeral for how many. */
export interface CountTheToysContent {
  /** How many toys a round may show */
  readonly numbers: readonly number[];
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The toys a round draws from */
  readonly toys: readonly ({ readonly kind: string } & Pick<
    ThingsThingsEntry,
    'name' | 'picture'
  >)[];
  readonly count: ContentInstruction;
  readonly howMany: ContentInstruction;
  readonly praise: ContentSpoken;
  readonly hint: ContentLine;
  readonly model: ContentSpoken;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** When the child chooses the right numeral */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When Pibbo shows the answer */
    readonly modelled: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Counting dance: Pibbo dances while a number is said and shown on each beat, from 1 to the last; the child can pause and choose Slow or Fast. */
export interface CountingDanceContent {
  /** The number the dance counts to. From 4, so the check game can ask what comes after three numbers; up to 10, the row of numbers the screen draws. Every number from 1 to this one needs a beat recording in Numbers. */
  readonly last: number;
  /** How long a beat lasts, in milliseconds. Fast must be shorter than Slow. A change of speed takes effect from the next beat. */
  readonly beatMs: {
    /** At Slow */
    readonly slow: number;
    /** At Fast */
    readonly fast: number;
  };
  /** Rounds in one play. Always 1: one dance makes one play, and Next goes back to Home. */
  readonly roundsPerPlay: number;
  /** The instruction, said when the screen opens and by Hear it again */
  readonly ask: ContentInstruction;
  /** At the end of the dance: the words before the last number */
  readonly allTheWay: ContentLine;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** When the last number is said. {last} is the number the dance counts to. Said after the last beat, and by Hear it again. */
    readonly done: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** The names on the speed switch. Shown, not said. */
    readonly speeds: {
      /** Slow */
      readonly slow: string;
      /** Fast */
      readonly fast: string;
    };
  };
}

/** Interface text: The words on a screen that are no activity's own: titles, labels on controls, what assistive technology announces, and lines put together around a number or a word. */
export interface InterfaceContent {
  /** The app shell, on every screen */
  readonly app: {
    /** The browser tab's title */
    readonly pageTitle: string;
    /** The skip link a keyboard user meets first */
    readonly skipLink: string;
  };
  /** Home */
  readonly home: {
    /** Home's heading, heard but not shown */
    readonly heading: string;
    /** What the group switch is called to a screen reader */
    readonly groups: string;
  };
  /** The check game */
  readonly checkGame: {
    /** The check game's heading, heard but not shown */
    readonly title: string;
    /** Heard for the pictures of a how-many question */
    readonly picturesToCount: string;
    /** Heard for the two sets of an add-together question */
    readonly sumPictures: string;
    /** The rhyme question: the check game's line, then the word */
    readonly rhymesWith: string;
    /** Heard for the sound shown in a letter-sound question */
    readonly theSound: string;
    /** Heard for the big letter shown in a letter-form question */
    readonly bigLetter: string;
    /** The find-the-word question: the check game's line, then the word */
    readonly findWord: string;
    /** Heard for the start of a sentence in a what-comes-next question */
    readonly theSentence: string;
    /** Shown for the start of a sentence in a what-comes-next question */
    readonly sentenceStart: string;
  };
  /** A guided lesson */
  readonly lesson: {
    /** The back button at the top, heard */
    readonly back: string;
    /** Under the path: the lessons' up-next line, then the next game's name */
    readonly upNext: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** The button that plays the next game */
    readonly play: string;
    /** The button shown once the lesson is done */
    readonly finished: string;
  };
  /** The grown-ups' area */
  readonly grownUp: {
    /** The gate's task; each slot takes a number's word from the numbers document */
    readonly gateTask: string;
    /** The button at the top of the area */
    readonly back: string;
    /** The area's heading */
    readonly title: string;
    /** The volume heading */
    readonly volume: string;
    /** The quiet volume */
    readonly quiet: string;
    /** The medium volume */
    readonly medium: string;
    /** The loud volume */
    readonly loud: string;
    /** The progress heading */
    readonly progress: string;
    /** What Pibbo keeps, under the progress heading */
    readonly progressText: InterfaceParagraph;
    /** The button that asks to clear progress */
    readonly clear: string;
    /** The question before progress is cleared */
    readonly confirmTitle: string;
    /** What clearing does, under the question */
    readonly confirmText: InterfaceParagraph;
    /** The button that keeps progress */
    readonly keep: string;
    /** The button that clears progress for good */
    readonly confirmClear: string;
    /** Shown and announced once progress is cleared */
    readonly cleared: string;
    /** The about heading */
    readonly about: string;
    /** What Pibbo is for, under the about heading */
    readonly aboutWhat: InterfaceParagraph;
    /** What Pibbo never does, under the about heading */
    readonly aboutPrivacy: InterfaceParagraph;
  };
  /** The parts several screens share */
  readonly parts: {
    /** An activity's picture on Home */
    readonly activityPicture: {
      /** Heard for an activity that cannot open offline */
      readonly needsInternet: string;
    };
    /** The bar under an activity */
    readonly answerBar: {
      /** The button while the child answers */
      readonly check: string;
      /** The button after a right or modelled answer */
      readonly next: string;
      /** The button after a wrong answer */
      readonly tryAgain: string;
      /** The button that ends a player's turn */
      readonly done: string;
    };
    /** A check game question */
    readonly checkQuestion: {
      /** What the answers are called to a screen reader */
      readonly choices: string;
    };
    /** The two cards of Which is bigger */
    readonly compare: {
      /** Heard for a card of one */
      readonly oneDot: string;
      /** Heard for a card of any other number */
      readonly dots: string;
    };
    /** The rug of things to count */
    readonly countSet: {
      /** What the rug is called to a screen reader */
      readonly rug: string;
      /** Heard for a thing already counted */
      readonly counted: string;
      /** Heard for a thing not yet counted */
      readonly countThis: string;
    };
    /** The rocket countdown */
    readonly countdown: {
      /** What the row of numbers is called */
      readonly track: string;
      /** Heard for a number not yet said */
      readonly notYet: string;
      /** What the numerals to choose are called */
      readonly choices: string;
      /** Heard for the rocket once it is off */
      readonly blastOff: string;
      /** Heard for the rocket on its way */
      readonly rising: string;
    };
    /** The counting dance */
    readonly dance: {
      /** Heard for Pibbo while the music plays */
      readonly dancing: string;
      /** Heard for Pibbo while the music is still */
      readonly resting: string;
      /** What the row of numbers is called */
      readonly numbers: string;
      /** The button before the dance begins */
      readonly start: string;
      /** The button while the music plays */
      readonly pause: string;
      /** The button once the music is paused */
      readonly keepDancing: string;
      /** What the speed switch is called */
      readonly speed: string;
    };
    /** The digit pad */
    readonly digitPad: {
      /** What the digit tiles are called */
      readonly write: string;
      /** The clear button, heard */
      readonly clear: string;
      /** Heard for the boxes once a digit is written */
      readonly wrote: string;
      /** Heard for the boxes while they are empty */
      readonly nothing: string;
    };
    /** The check game's results */
    readonly earnedPictures: {
      /** The button back to Home */
      readonly home: string;
    };
    /** The grown-ups' gate */
    readonly gate: {
      /** The close button, heard */
      readonly close: string;
      /** The gate's heading */
      readonly title: string;
      /** Heard for the dots as numbers are touched */
      readonly touched: string;
      /** What the number keys are called */
      readonly keys: string;
      /** The note under the keys */
      readonly note: string;
    };
    /** The way in for a grown-up, on Home */
    readonly grownUpEntry: {
      /** The padlock button, heard */
      readonly label: string;
    };
    /** A lesson's path */
    readonly lessonPath: {
      /** What a path of one game is called */
      readonly oneGame: string;
      /** What a path of more games is called */
      readonly games: string;
      /** Shown above each game's name */
      readonly game: string;
      /** Heard for a game already played */
      readonly stepDone: string;
      /** Heard for the game to play now */
      readonly stepNow: string;
      /** Heard for a game not yet open */
      readonly stepLater: string;
    };
    /** The skip-count number line */
    readonly numberLine: {
      /** What the step switch is called */
      readonly countBy: string;
      /** Each option of the step switch */
      readonly by: string;
      /** Heard for the line; {said} is the numbers said so far */
      readonly line: string;
      /** What the numerals to choose are called */
      readonly choices: string;
    };
    /** A pair match of letters and sounds, or big and small letters */
    readonly pairs: {
      /** The big letters' column: its head and its name */
      readonly big: string;
      /** The small letters' column: its head and its name */
      readonly small: string;
      /** The letters' column, heard */
      readonly letters: string;
      /** The sounds' column, heard */
      readonly sounds: string;
      /** Heard for a big letter */
      readonly bigLetter: string;
      /** Heard for a letter */
      readonly letter: string;
      /** Heard for a small letter */
      readonly smallLetter: string;
      /** Heard for a sound and its picture */
      readonly sound: string;
      /** Heard for either side of a matched pair */
      readonly matched: string;
    };
    /** Pibbo, drawn */
    readonly pibbo: {
      /** Heard for the drawing of Pibbo */
      readonly label: string;
    };
    /** The pictures to choose from */
    readonly picturePick: {
      /** What the pictures are called */
      readonly pictures: string;
    };
    /** The progress bar at the top of an activity */
    readonly progressBar: {
      /** What the bar is called */
      readonly label: string;
    };
    /** The shell every activity shares */
    readonly roundShell: {
      /** The close button at the top, heard */
      readonly leave: string;
      /** The speaker button beside the instruction, heard */
      readonly hear: string;
    };
    /** Build a sentence */
    readonly sentenceBuilder: {
      /** What the sentence strip is called */
      readonly sentence: string;
      /** Heard for a word in the strip */
      readonly takeBack: string;
      /** Shown in the empty strip */
      readonly empty: string;
      /** What the word bank is called */
      readonly words: string;
      /** Heard for a word already in the strip */
      readonly used: string;
    };
    /** Spell by sound */
    readonly spellBoxes: {
      /** What the boxes are called */
      readonly boxes: string;
      /** Heard for a filled box */
      readonly remove: string;
      /** Heard for an empty box */
      readonly empty: string;
      /** Heard for a box's speaker */
      readonly hear: string;
      /** What the letter bank is called */
      readonly letters: string;
    };
    /** Spot the word */
    readonly spot: {
      /** Shown above the dots */
      readonly found: string;
      /** Heard for the dots */
      readonly count: string;
      /** Heard for a word already found */
      readonly wordFound: string;
    };
    /** Beside the rug: the count, then the numerals */
    readonly tally: {
      /** Shown above the count */
      readonly counted: string;
      /** Shown above the numerals */
      readonly howMany: string;
    };
    /** The ten-frames of things to count */
    readonly tenframes: {
      /** What the frames are called */
      readonly frames: string;
      /** Heard for a thing already counted */
      readonly counted: string;
      /** Heard for a thing not yet counted */
      readonly countThis: string;
    };
    /** Add together's two players */
    readonly turnSets: {
      /** The first player */
      readonly star: string;
      /** The second player */
      readonly moon: string;
      /** Shown beside each player */
      readonly adds: string;
      /** What the player's buttons are called */
      readonly turn: string;
      /** The minus button, heard */
      readonly takeAway: string;
      /** The plus button, heard */
      readonly addOne: string;
      /** What the numerals to choose are called */
      readonly altogether: string;
    };
    /** Words and pictures */
    readonly wordPictures: {
      /** The words' column, heard */
      readonly words: string;
      /** The pictures' column, heard */
      readonly pictures: string;
      /** Heard for a picture whose word begins with a consonant */
      readonly pictureOfA: string;
      /** Heard for a picture whose word begins with a, e, i, o or u */
      readonly pictureOfAn: string;
      /** Heard for either side of a matched pair */
      readonly matched: string;
    };
    /** A word's letter tiles */
    readonly wordTiles: {
      /** What the tiles are called */
      readonly tiles: string;
      /** Heard for a tile already heard */
      readonly says: string;
      /** Heard for the next tile */
      readonly tapToHear: string;
      /** Heard for the vowel the quiet e changes */
      readonly changed: string;
      /** The letter on the quiet e tile */
      readonly e: string;
      /** Shown under the quiet e once it is added */
      readonly quiet: string;
      /** Heard for the quiet e before it is added */
      readonly addE: string;
      /** Heard for the quiet e once added, while it can be taken away */
      readonly takeE: string;
      /** Heard for the quiet e once it can no longer change */
      readonly quietE: string;
      /** What the choices of the first two sounds are called */
      readonly firstTwo: string;
      /** Heard for a choice of two letters */
      readonly choice: string;
      /** The blend button */
      readonly readFast: string;
    };
    /** Pibbo's name, drawn */
    readonly wordmark: {
      /** Heard for the wordmark on Home */
      readonly label: string;
    };
  };
}

/** Guided lessons: Each lesson leads a child through three to six activities in a fixed order. */
export interface LessonsContent {
  readonly lessons: readonly {
    readonly id: string;
    /** The small line above the title */
    readonly kicker: string;
    readonly title: string;
    readonly recording: string;
    readonly activities: readonly string[];
  }[];
  readonly lines: {
    readonly upNext: ContentLine;
    readonly done: ContentLine;
    readonly picture: ContentLine;
  };
}

/** Letter sounds: The child touches a letter, then the sound it makes, until each of four letters is joined to its sound. */
export interface LetterSoundsContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The four letters and their sounds. Every round shows all four: the letters in this order, the sounds in another. Each sound is shown with a picture of a word it begins. */
  readonly pairs: readonly {
    /** The sound */
    readonly sound: LexiconSoundsEntry;
    /** A word it begins. Announced with the sound: the sound /m/, as in map. */
    readonly asIn: string;
    /** The picture of that word */
    readonly picture: string;
  }[];
  /** Asking the child to match the letters */
  readonly instruction: ContentInstruction;
  /** Praise. Shown and said once all four are matched. */
  readonly praise: ContentLine;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen’s title */
    readonly title: string;
  };
}

/** Words and sounds: Every sound Pibbo can say and every word it can show. Activities name them by key. */
export interface LexiconContent {
  /** Sounds, by key */
  readonly sounds: Readonly<
    Record<
      string,
      {
        /** The letters on the tile */
        readonly letters: string;
        /** How the sound is written, for a screen reader and a recording that cannot play */
        readonly shown: string;
        /** The sound alone, with no vowel added */
        readonly recording: string;
      }
    >
  >;
  /** Words, by their spelling */
  readonly words: Readonly<
    Record<
      string,
      {
        /** Its sounds, in order */
        readonly sounds?: readonly LexiconSoundsEntry[];
        /** A longer word's syllables, in order */
        readonly syllables?: readonly {
          readonly letters: string;
          readonly sounds: readonly LexiconSoundsEntry[];
          readonly shown: string;
          readonly recording: string;
        }[];
        readonly picture: string;
        readonly recording: string;
        /** For a silent-e word: the word without its e */
        readonly withoutE?: { readonly word: string } & LexiconWordsEntry;
      }
    >
  >;
}

/** Numbers: Every number Pibbo can say: its word, its recording, and the beat the counting dance says it on. */
export interface NumbersContent {
  /** Numbers, by numeral */
  readonly numbers: Readonly<
    Record<
      string,
      {
        /** The number in words */
        readonly word: string;
        readonly recording: string;
        /** The number said over one beat of the dance */
        readonly beat?: string;
      }
    >
  >;
}

/** Rhyme time: The child hears a word and chooses every card whose word rhymes with it, then checks the choice. */
export interface RhymeTimeContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The instruction, either side of the word asked */
  readonly ask: {
    /** Before the word */
    readonly before: ContentLine;
    /** After the word */
    readonly after: ContentLine;
  };
  /** Before the answer. Shown and said before the word and its rhymes when Pibbo shows the answer after the third wrong Check. */
  readonly listen: ContentLine;
  /** The rounds: a word and the cards offered with it. A round is never the one just played. A set shows four cards: its rhymes and its other words together. */
  readonly sets: readonly {
    /** The word asked */
    readonly target: { readonly word: string } & Pick<LexiconWordsEntry, 'picture' | 'recording'>;
    /** The ending the rhymes share. Marked on the word asked; the word and each rhyme end in it. */
    readonly end: string;
    /** The cards that rhyme, in the order they are named */
    readonly rhymes: readonly ({ readonly word: string } & Pick<
      LexiconWordsEntry,
      'picture' | 'recording'
    >)[];
    /** The cards that do not rhyme. At least two: the check game offers a rhyme beside two of them. */
    readonly others: readonly ({ readonly word: string } & Pick<
      LexiconWordsEntry,
      'picture' | 'recording'
    >)[];
    /** After a wrong Check. Shown and said with Try again. */
    readonly hint: ContentLine;
    /** The ending they share. Said after the word and its rhymes, in the praise and in the answer. */
    readonly allEnd: ContentLine;
  }[];
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** The instruction. {word} is the word asked. */
    readonly ask: {
      readonly text: string;
      readonly say: ContentSay;
      /** Drawn as a tap or a question */
      readonly picture: 'tap' | 'ask';
    };
    /** Drawn between the names of the word and its rhymes. Followed by a space: cat, hat, bat. */
    readonly namesSeparator: string;
    /** When exactly the rhymes are chosen. {names} is the word asked and its rhymes, the first with a capital letter; {allEnd} is the set's ending line. */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When Pibbo shows the answer. {names} is the word asked and its rhymes; {allEnd} is the set's ending line. */
    readonly modelled: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Rocket countdown: A start number is shown and the child chooses each next number down, from three numerals, until the rocket blasts off at 0. */
export interface RocketCountdownContent {
  /** The smallest number a round may start from */
  readonly smallest: number;
  /** The largest number a round may start from. Every number from 0 to this one is said, so each needs a recording in Numbers. */
  readonly largest: number;
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The question, said after the number the child is at */
  readonly ask: ContentInstruction;
  /** After a wrong choice: the words before the number */
  readonly goingDownFrom: ContentLine;
  /** After a wrong choice: the words after the number */
  readonly tryAgain: ContentLine;
  /** At 0: said after zero, and shown in place of the question */
  readonly blastOff: ContentLine;
  /** Praise. Not said on this screen today: Blast off! is its praise. */
  readonly praise: ContentSpoken;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** While counting down: the number the child is at, then the question. {current} is the number the child is at. */
    readonly ask: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When the child chooses a wrong numeral. {current} is the number the child goes on from. */
    readonly retry: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When the child reaches 0. Zero is said, then Blast off! */
    readonly done: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Skip-count: The child hops along a number line from 0, choosing where each hop lands from three numerals; a switch changes the step. */
export interface SkipCountContent {
  /** The steps a line may hop by. The switch offers them in this order. Each needs its own line under Hop by and under You counted by. */
  readonly steps: readonly number[];
  /** How many hops make a line. A line ends at the step times this many, and every number it lands on needs a recording in Numbers. Up to 10: the number line draws ten hops at most. */
  readonly hops: number;
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** Hop by, for each step. Said and shown before the question. */
  readonly hopBy: Readonly<Record<string, ContentLine>>;
  /** The question, said after the step's Hop by line */
  readonly ask: ContentInstruction;
  /** After a wrong choice: the words before the step */
  readonly countOn: ContentLine;
  /** After a wrong choice: the words between the step and the number the line has reached */
  readonly moreFrom: ContentLine;
  /** At the end of the line: the words before the last number */
  readonly allTheWay: ContentLine;
  /** You counted by, for each step. The words before the last number, shown once the line is done and said by Hear it again. */
  readonly countedBy: Readonly<Record<string, ContentLine>>;
  /** Praise. Not said on this screen today: the line at the end of the number line is its praise. */
  readonly praise: ContentSpoken;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** While hopping: the step's Hop by line, then the question. {hopBy} is the Hop by line of the round's step. */
    readonly ask: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When the child chooses a wrong numeral. {step} is the round's step and {current} the number the line has reached. */
    readonly retry: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When the child lands on the last number. {last} is the number the line ends at. */
    readonly done: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** Once the line is done, in place of the question. {countedBy} is the You counted by line of the round's step and {last} the number the line ends at. Said by Hear it again. */
    readonly counted: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Sound it out: The child touches each letter of a word to hear its sound, blends the sounds into the word, then chooses the word’s picture from three. */
export interface SoundItOutContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The words a round draws from. At least three: a round offers the word’s picture and two other words’ pictures. A word is read by its sounds, or a longer word by its syllables; a silent-e word also shows the word without its e. */
  readonly words: readonly ({ readonly word: string } & LexiconWordsEntry)[];
  /** What Pibbo asks as the round goes on */
  readonly instructions: {
    /** Asking the child to touch each letter */
    readonly sounding: ContentInstruction;
    /** Asking the child to blend, once every sound is heard */
    readonly ready: ContentInstruction;
    /** Asking for the word’s picture. Shown followed by the word in quotes, and said followed by the word’s recording. */
    readonly picking: ContentInstruction;
  };
  /** Praise. Said before the word when the child chooses the right picture. */
  readonly praise: ContentSpoken;
  /** After a wrong picture. Shown and said; then Pibbo blends the word again. */
  readonly hint: ContentLine;
  /** The words before the answer. Said before the word when Pibbo shows the answer after the third wrong picture. */
  readonly model: ContentSpoken;
  /** The first two sounds. Asked after blending a word that starts with two single-letter consonants, such as s and t in stop. */
  readonly firstTwo: {
    /** The question */
    readonly instruction: ContentInstruction;
    /** When both sounds are chosen. Said after the two sounds. */
    readonly praise: ContentLine;
    /** Before the two sounds, when one alone is chosen */
    readonly listen: ContentLine;
    /** After the two sounds, when one alone is chosen */
    readonly again: ContentLine;
  };
  /** A silent-e word. Shown while the child adds the quiet e to the word without it. */
  readonly silentE: {
    /** Asking the child to add the e */
    readonly instruction: ContentInstruction;
    /** The rule, shown either side of the vowel the e changes */
    readonly rule: {
      /** Before the vowel */
      readonly before: string;
      /** After the vowel */
      readonly after: string;
    };
    /** The note beside the picture while the e waits */
    readonly waiting: string;
    /** The note beside the picture once the e is added */
    readonly added: string;
  };
  /** A longer word, read one syllable at a time */
  readonly syllables: {
    /** The instruction, either side of the syllable to touch */
    readonly ask: {
      /** Before the syllable */
      readonly before: ContentLine;
      /** After the syllable */
      readonly after: ContentLine;
      /** Drawn as a tap or a question */
      readonly picture: 'tap' | 'ask';
    };
    /** The rule, shown after the syllables */
    readonly rule: string;
  };
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen’s title */
    readonly title: string;
    /** Asking for the word’s picture */
    readonly picking: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When the child chooses the right picture */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When Pibbo shows the answer */
    readonly modelled: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When both first sounds are chosen. The two sounds fill first and second. */
    readonly firstTwoRight: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** When one first sound alone is chosen. The two sounds fill first and second, shown as written for a screen reader. */
    readonly firstTwoRetry: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** Asking for the next syllable of a longer word */
    readonly syllableAsk: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** Drawn between a longer word’s syllables in the rule. With a space either side: sun · set. */
    readonly syllableSeparator: string;
  };
}

/** Spell by sound: The child hears a word, fills one box for each of its sounds from a bank of letters, then checks it. */
export interface SpellBySoundContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** Said before the word. The first part of the question; the word comes after it. */
  readonly listen: ContentLine;
  /** Said after the word. The last part of the question, and what Hear it again says while the boxes are filled. */
  readonly pick: ContentLine;
  /** When every box is filled */
  readonly full: ContentLine;
  /** After a check that does not match. Shown with Try again, which takes out only the letters that do not match. */
  readonly hint: ContentLine;
  /** Said after the sounds and before the word, when it is right */
  readonly praise: ContentLine;
  /** The words a round may ask. Each word has at most three sounds, one letter each: the screen draws three boxes. A round never asks the word just played, so give at least two. */
  readonly words: readonly ({ readonly word: string } & Pick<
    LexiconWordsEntry,
    'sounds' | 'picture' | 'recording'
  >)[];
  /** The letters the bank draws its other letters from. One-letter sounds only. The bank shows six letters: the word's own and others from here, so give at least six. */
  readonly letters: readonly LexiconSoundsEntry[];
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** While the child fills the boxes: Listen, the word, then Pick. {word} is the round's word. */
    readonly asking: {
      readonly text: string;
      readonly say: ContentSay;
      /** Drawn as a tap or a question */
      readonly picture: 'tap' | 'ask';
    };
    /** How the line When every box is filled is drawn. It is also the instruction after a check that does not match. */
    readonly fullPicture: 'tap' | 'ask';
    /** When the word is right. {sounds} is the word's letters, one for each sound, joined by a dash; {word} is the word. */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Spot the word: The child hears a common word and touches every one of it in a short story. */
export interface SpotTheWordContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The story, one word at a time. Each word as it is shown, with its capital and the stop or comma after it: The, mat. Every word is a touch target, and the screen holds 22 with nothing scrolling. */
  readonly story: readonly string[];
  /** The common words a round asks for. Each is in the story at least once, ignoring capitals and stops, and the number of times it is there is said in the praise. At least three: the check game offers three of them as choices. */
  readonly words: readonly {
    /** The word, in lowercase */
    readonly word: string;
    /** The word said alone */
    readonly recording: string;
  }[];
  /** Said before the word in the question. Find every, the word, in the story. */
  readonly find: ContentLine;
  /** Said after the word in the question */
  readonly inStory: ContentLine;
  /** Said before the word in the praise. You found, the word, the number, times. */
  readonly praise: ContentLine;
  /** Said after the number in the praise */
  readonly times: ContentLine;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen’s title */
    readonly title: string;
    /** The question: Find every, the word, in the story. {word} is the round’s common word. */
    readonly asking: {
      readonly text: string;
      readonly say: ContentSay;
      /** Drawn as a tap or a question */
      readonly picture: 'tap' | 'ask';
    };
    /** When every one is found. {word} is the common word; {count} is how many times it is in the story, said by the number’s recording. */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
    /** Announced when another word of the story is touched. For a screen reader only. {word} is the common word; {chosen} is the story word touched, as it is shown. */
    readonly retry: {
      readonly text: string;
      readonly say?: ContentSay;
    };
    /** Announced when one of the words is found. For a screen reader only. {word} is the common word; {found} is how many are found and {total} how many there are. */
    readonly found: {
      readonly text: string;
      readonly say?: ContentSay;
    };
  };
}

/** Things to count: The things a child counts, each with its name and its picture. */
export interface ThingsContent {
  /** Things, by key */
  readonly things: Readonly<
    Record<
      string,
      {
        /** One of them */
        readonly name: string;
        /** More than one of them */
        readonly plural?: string;
        readonly picture: string;
      }
    >
  >;
}

/** Which is bigger?: Two numbers, each a numeral over its dots in ten-frames; the child chooses the bigger. */
export interface WhichIsBiggerContent {
  /** The smallest number a card may show */
  readonly smallest: number;
  /** The largest number a card may show. Up to 20: a card draws its dots in two ten-frames at most. */
  readonly largest: number;
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** Asking which number is bigger */
  readonly ask: ContentInstruction;
  /** The words between the two numbers. Said after the bigger number and before the smaller when the child is right. */
  readonly biggerThan: ContentLine;
  /** After a wrong choice. Shown and said while the extra dots of the bigger number are marked. */
  readonly retry: ContentLine;
  /** Praise. Said after the comparison when the child is right. */
  readonly praise: ContentSpoken;
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen's title */
    readonly title: string;
    /** When the child chooses the bigger number */
    readonly right: {
      readonly text: string;
      readonly say: ContentSay;
    };
  };
}

/** Words and pictures: The child touches a word on a theme to hear its sounds, then touches its picture, until every word is joined to its picture. */
export interface WordsAndPicturesContent {
  /** Rounds in one play */
  readonly roundsPerPlay: number;
  /** The themes a round draws from. Each round shows one theme, chosen at random: its words in this order in one column, their pictures in another order in the other. */
  readonly themes: readonly {
    /** The theme. In lowercase, as the lines say it: by the sea. */
    readonly name: string;
    /** Its words, in order. Two to four: the board holds four pairs at most. Touching a word speaks its sounds, so each word needs its sounds, a picture and a recording. */
    readonly words: readonly ({ readonly word: string } & Pick<
      LexiconWordsEntry,
      'sounds' | 'picture' | 'recording'
    >)[];
    /** Asking the child to join the words to their pictures. Names the theme: By the sea! Read a word, then tap its picture. */
    readonly instruction: ContentInstruction;
    /** Praise. Shown and said once every pair is joined. Names the theme. */
    readonly praise: ContentLine;
  }[];
  /** The lines the screen puts together */
  readonly texts?: {
    /** The screen’s title */
    readonly title: string;
    /** Announced when a word is held and another word’s picture is touched. For a screen reader only. {word} is the held word; {picture} is the picture’s name, such as Picture of a sun. */
    readonly retry: {
      readonly text: string;
      readonly say?: ContentSay;
    };
    /** Announced when a word is joined to its picture. For a screen reader only. {word} is the word; {picture} is the picture’s name; {found} is how many pairs are joined and {total} how many there are. */
    readonly matched: {
      readonly text: string;
      readonly say?: ContentSay;
    };
  };
}

/** The content of a document of each kind, by the kind's name. */
export interface ContentByKind {
  readonly 'add-together': AddTogetherContent;
  readonly 'big-and-small-letters': BigAndSmallLettersContent;
  readonly 'build-a-sentence': BuildASentenceContent;
  readonly catalogue: CatalogueContent;
  readonly 'check-game': CheckGameContent;
  readonly 'count-and-write': CountAndWriteContent;
  readonly 'count-the-toys': CountTheToysContent;
  readonly 'counting-dance': CountingDanceContent;
  readonly interface: InterfaceContent;
  readonly lessons: LessonsContent;
  readonly 'letter-sounds': LetterSoundsContent;
  readonly lexicon: LexiconContent;
  readonly numbers: NumbersContent;
  readonly 'rhyme-time': RhymeTimeContent;
  readonly 'rocket-countdown': RocketCountdownContent;
  readonly 'skip-count': SkipCountContent;
  readonly 'sound-it-out': SoundItOutContent;
  readonly 'spell-by-sound': SpellBySoundContent;
  readonly 'spot-the-word': SpotTheWordContent;
  readonly things: ThingsContent;
  readonly 'which-is-bigger': WhichIsBiggerContent;
  readonly 'words-and-pictures': WordsAndPicturesContent;
}

/** The name of a kind of content document. */
export type ContentKind = keyof ContentByKind;

/** The kinds whose documents are activities a child can open. */
export type ActivityKind =
  | 'add-together'
  | 'big-and-small-letters'
  | 'build-a-sentence'
  | 'count-and-write'
  | 'count-the-toys'
  | 'counting-dance'
  | 'letter-sounds'
  | 'rhyme-time'
  | 'rocket-countdown'
  | 'skip-count'
  | 'sound-it-out'
  | 'spell-by-sound'
  | 'spot-the-word'
  | 'which-is-bigger'
  | 'words-and-pictures';
