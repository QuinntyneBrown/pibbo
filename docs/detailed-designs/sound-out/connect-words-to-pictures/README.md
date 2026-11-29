# Connect words to pictures

## Overview

A round shows words on one theme ("by the sea" or "dress-up box", chosen by the random source; ADR 0035) in one column and their pictures in another, in a different order. The child touches a word, which sounds out, then its picture. No drag is needed. ADR 0023 records how this design was brought in line with the mocks (`docs/mocks/pages/words-and-pictures/`).

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`WordsAndPictures`** — route component in `pibbo` (`/read/word-pictures`), loaded by `loadComponent` when the child chooses the activity. It holds the round in a signal, asks the rules for every touch, plays recordings through `AUDIO_PLAYER` one after another, times praise and the shake with `CLOCK`, and provides its own `ASSET_PRELOADER` so its fetches end when the child leaves.
- **`WordPictures`** — presentation component in `@pibbo/components` (selector `pb-word-pictures`). It draws the mock's `.pairs.pairs--pictures`: the words (`.pair__word`) in one column and their pictures in the other, each a `.pair--tall` target. The held word is `aria-pressed`; a matched pair takes its colour and corner shape and "matched" in its name, and is disabled; a missed picture carries `.pair--miss`. It takes signal inputs, emits `word` and `picture` outputs, and injects no service.
- **Layout** — `WordPictures` is the game area's size container: rows share its height, never under 60 × 60 px. The page asks `RoundShell` for `shell--fit`, the mock's small-screen rules; on a phone on its side the words and pictures make one row, words on the left, because two rows of 60 px do not fit at 568 × 320 (ADR 0023 #6).
- **`WordPicturesRound`** — the immutable round state in `@pibbo/domain/sounds` (`matching`, `right`): the theme, its words in the content's order, the same words as pictures in a shuffled order, the held word and the words found. Every transition returns a new value.
- **`startWordPicturesRound`, `holdWord`, `matchPicture`, `wordJoined`, `pictureJoined`, `joinColour`, `wordPicturesAssets`** — pure functions in `@pibbo/domain/sounds`. The theme and the pictures' order come from the injected `RandomSource`, never the words' own order. Holding a word returns its sound recordings to speak in turn; matching returns the word (a join) or the word and the picture's word (a miss, which lets the word go). Unit-tested.
- **`WORD_PICTURES`** — the content (themes, rounds a play) in `sound-out-content.json`. A theme names its words, its instruction and its praise. Its words come from Sound it out's `words` or from `wordPictures.words`, the activity's own words in the same shape (sounds by key, picture, recording), so hat, cap and teddy do not join Sound it out (ADR 0035 #5). The themes are "by the sea" (boat, ship, sun) and "dress-up box" (hat, cap, cape, teddy). `tools/content/check-content.mjs` checks it before every build: every activity word has its picture, recording and recorded sounds that spell it, and every theme names two to four known words once each.
- **`AudioPlayer`** — contract in `@pibbo/api` bound to `AUDIO_PLAYER`. Playing a recording stops the one before it; a recording that cannot play never blocks the round, because every word is shown and every picture has a text alternative.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-018` | `L1-016` | Connect words to pictures. A round shows related words on one theme in one column and their pictures in another, in a different order: two to four pairs. |

Acceptance criteria of `L2-018` (Connect words to pictures):

1. Given words and pictures shown, when the child touches a word and then its picture, then the word is spoken, and the two are joined in the same colour, marked as matched and no longer take a touch; when the child touches a word and then another picture, then the word and the picture's word are both spoken, the picture gives a small shake (none with reduced motion), the word is let go, and they stay apart with nothing taken away.
2. Given any word in the round, when it is touched, then it is held and its sounds are spoken in turn as in L2-012 ("b", "oa", "t"), never the letters' names, for the child to blend; given no word is held, when a picture is touched, then its word is spoken.
3. Given all pairs joined, when the round ends, then brief praise naming the theme is spoken and shown ("You read all the by the sea words!") and Next is offered.
4. Given any pairing, when made, then it needs two touches and no drag; there is no timer and no limit on tries.
5. Given a new round, when it starts, then the random source chooses the theme "by the sea" or "dress-up box"; given "dress-up box", then "Dress-up box! Read a word, then tap its picture." is spoken and shown, hat, cap, cape and teddy are shown with their pictures, and when all four are joined "You read all the dress-up box words!" is spoken and shown.

## Diagrams

The context and container diagrams are shared with every activity and draw a content API that does not exist yet; this activity's content is bundled in the app.

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for connect words to pictures](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Nothing a child does is sent anywhere.

![C4 container view for connect words to pictures](diagrams/c4-container.png)

### Components

`WordsAndPictures` composes `WordPictures` for presentation and calls the round rules for every decision. The page is the only part that injects tokens; the rules hold no Angular dependency.

![C4 component view for connect words to pictures](diagrams/c4-component.png)

### Class structure

`WordPicturesRound` is the value the rules transform; `WordsAndPictures` holds it in a signal and passes it to `WordPictures`.

![Class diagram for connect words to pictures](diagrams/class.png)

### Pair a word with its picture

A touched word sounds out. Its picture joins the pair and speaks the word; another picture speaks both, shakes and lets the word go. The final pair ends with praise naming the theme.

![Sequence for pair a word with its picture](diagrams/sequence-pair-word-picture.png)

## Open questions

- The repository owner chose the themes "by the sea" and "dress-up box" (ADR 0035). Further themes and words, how many pairs a round shows (two to four) and in what order themes come are content decisions, not made here. "By the sea" keeps three words; the mock also draws sunset, which can join as a content change.
- The recordings are placeholders, like every recording so far.
