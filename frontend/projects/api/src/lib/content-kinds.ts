// Generated from backend/content/kinds by tools/content-api/generate-kinds.mjs. Do not edit:
// change the kind, and run the generator. The build fails if this drifts.
//
// Each type is a content document as the content API serves it: every embedded reference is
// the entry it names.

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

/** The content of a document of each kind, by the kind's name. */
export interface ContentByKind {
  readonly catalogue: CatalogueContent;
  readonly 'check-game': CheckGameContent;
  readonly 'count-the-toys': CountTheToysContent;
  readonly lessons: LessonsContent;
  readonly lexicon: LexiconContent;
  readonly numbers: NumbersContent;
  readonly things: ThingsContent;
}

/** The name of a kind of content document. */
export type ContentKind = keyof ContentByKind;

/** The kinds whose documents are activities a child can open. */
export type ActivityKind = 'count-the-toys';
