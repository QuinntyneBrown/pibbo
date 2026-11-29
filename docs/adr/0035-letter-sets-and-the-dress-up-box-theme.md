# 0035: Letter sets M N H R and E F Q T, and the Dress-up box theme

**Status:** Accepted (issue #289); amends ADR 0017 and ADR 0023

## Context

`AGENTS.md` leaves which sounds and words an activity covers undecided, and never decided in
code; ADR 0017 and ADR 0023 kept Big and small letters to the mock's cast (A B D G) and Words and
pictures to one theme ("by the sea"). The mocks have always drawn more, through URL options in
`docs/mocks/assets/pairs.js`: the letter sets "A B D G", "M N H R" and "E F Q T", and the theme
"Dress-up box" (hat, cap, cape, teddy). `docs/ui-inventory.md` lists them as content the code
does not have. The repository owner has now decided, through the inventory and issue #289, that
the activities include them.

## Decision

1. **The owner's decision, recorded here.** Big and small letters serves three sets: A B D G,
   M N H R and E F Q T. Words and pictures serves two themes: "by the sea" and "dress-up box"
   (hat, cap, cape, teddy). Nothing else about coverage or order is decided: more sets, more
   themes and their order stay open, and are added as content, never as code.
2. **The mocks draw them as static states first**: `big-and-small-letters/set-mnhr` and
   `set-efqt`, and `words-and-pictures/dress-up`, beside the URL options that already drew them.
3. **A round chooses with the injected random source.** `letterForms` in
   `sound-out-content.json` now holds `sets`, each a list of pairs; `startLetterFormsRound`
   chooses a set, then orders its small letters, so a round never mixes sets. Words and pictures
   already chose a theme this way (ADR 0023 #5). Consecutive rounds may repeat a set or a theme:
   there is no rule against it, and none is invented here.
4. **The check game follows.** Its small-for-big question chooses a set, then a pair in it, and
   offers small letters from the same set; its word-for-picture question already chose a theme.
5. **Theme words need not be Sound it out's words.** A theme names its words from Sound it out's
   `words` or from `wordPictures.words`, the activity's own words in the same shape (sounds by
   key, a picture and a recording). Hat, cap and teddy are there, so they do not join Sound it
   out, Spell by sound or the check game's reading questions, which no one decided. Cape is Sound
   it out's word.
6. **Content is data, checked at build.** The new sounds h, r, f, q ("kw", never "kyoo"), dd and
   y (as in teddy, "ee") and the theme's instruction, praise and words have placeholder
   recordings, like every recording so far, and the pictures come from the mocks' assets.
   `tools/content/check-content.mjs` checks every set (two to four pairs, no sound twice in a
   set), every activity word (picture, recording, recorded sounds that spell it, at most four
   tiles) and every theme word.
7. **The letterforms hold.** Andika (ADR 0003, ADR 0017 #5) draws M N H R and E F Q T distinct
   from one another and their small forms; q keeps its descender apart from p, b and d. No new
   component, token or style is needed.

## Consequences

ADR 0017's consequence ("which letters the activity covers ... stay open") and ADR 0023's
("which themes and words the activity covers ...") now stand only for what lies beyond these
three sets and two themes. The real recordings, the consonant audit and the order in which sets
and themes come remain open. The mock draws "by the sea" with four words (boat, ship, sun,
sunset); the content keeps three, as ADR 0023 #5 left it.
