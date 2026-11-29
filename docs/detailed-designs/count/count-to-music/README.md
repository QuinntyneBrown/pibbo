# Count to music

## Overview

A rhythm plays while a *figure*, Pibbo, makes one simple move on each *beat*. On each beat the next number, from 1 to 20, is spoken and its numeral shown and marked in a row of the numbers, drawn in rows of ten so 11 sits under 1, for the child to chant along. The child starts the music, can pause it and keep dancing, and chooses Slow or Fast. No microphone or camera is used. With sound off each beat still shows; with reduced motion Pibbo keeps still and the numeral change alone shows the beat (ADR 0014; the range is ADR 0036).

- **beat** — one tick of the dance: 900 ms at Slow, 600 ms at Fast; each beat says the next number
- **figure** — Pibbo, who cheers while the music plays and sways on every other beat

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`CountingDance`** — route component in `pibbo` (`pb-counting-dance`, `/count/dance`), loaded by `loadComponent` when the child chooses the activity. It holds the `DanceRound` in a signal, schedules one beat at a time with the injected `CLOCK`, plays each beat's recording through `AUDIO_PLAYER` and hands state to the presentation component. Pause, the tab being hidden and leaving cancel the next beat and stop the recording.
- **`Dance`** — presentation component in `@pibbo/components` (`pb-dance`, the mock's `.dance`, `.chant` and `.controls`). The `.chant` is a grid of ten columns (five on a phone upright; on a short one Pibbo sits over the numeral beside it), so 1 to 20 fit every width with nothing to scroll. It takes the round as signal inputs and emits `toggled` (Start the music, Pause, Keep dancing) and `paced` (Slow, Fast); it injects no service.
- **`DanceRound`** — immutable round state in `@pibbo/domain/counting`: `ready`, `playing`, `paused`, `done`, the number said and the beat's speed.
- **Dance rules** — `startDance`, `playDance`, `danceBeat`, `pauseDance` and `danceAt`, pure functions with unit tests. `COUNTING_DANCE` is the content, read from `counting-dance-content.json`: the last number (20), the beat lengths and the lines; `beatRecording(n)` names each beat's recording and `danceRecordings` lists every recording a dance can play, which the page preloads. `tools/content/check-content.mjs` checks before every build that each beat from 1 to the last, both lines and the last number's praise are recorded.
- **`AudioPlayer`** — contract in `@pibbo/api` bound to `AUDIO_PLAYER`. Each beat is one recording, the number said over that beat of the rhythm, so a new beat stops the one before and sound never piles up. A recording that cannot play resolves as `failed`; the beat is shown and the dance goes on.
- **`Loudness`** — recordings are mastered to at most −16 LUFS and within 2 LU of the others; this is checked on the content set, not at run time.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-009` | `L1-007` | Count to music. A rhythm plays while a figure makes a simple move on each beat; the numbers 1-20 are spoken and shown on the beat for the child to chant along to (ADR 0036). The child starts the music, can pause it and keep dancing, and chooses Slow or Fast. No microphone or camera is used. |

Acceptance criteria of `L2-009` (Count to music):

1. Given the round has started, when each beat plays, then the next number is spoken, its numeral is shown and marked in the row of numbers, and the figure moves once.
2. Given the device sound is off, when the round plays, then the numeral and a visual beat pulse still show each count.
3. Given reduced motion is on, when the round plays, then the figure does not move and the numeral change alone shows the beat.
4. Given the round is playing, when the child touches Pause, then the music and numbers stop within 200 ms, and Keep dancing resumes from the same number, saying the next one.
5. Given the round's audio, when measured, then its integrated loudness does not exceed -16 LUFS and matches the other recordings within 2 LU.
6. Given any music round, when it runs, then no microphone or camera permission is requested.
7. Given the round is playing, when the tab is hidden, then the music and motion stop, and nothing plays again until the child touches Keep dancing.
8. Given the last number is said, when the dance ends, then "You danced all the way to 20!" is spoken and shown, and Next goes back to Home.
9. Given the dance is shown at any width, from a 320 × 568 phone upright to a desktop, upright or on its side, when the row of numbers 1 to 20 is drawn, then it is in rows of ten (11 under 1; rows of five on a phone upright), every number has its own recording, and nothing scrolls.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

The diagrams predate ADR 0014 and still name `CountToMusicPage`, `BeatFigureComponent` and a `BeatScheduler`; the text above is current.

![C4 system context for count to music](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Content arrives from `Pibbo.Api` through the service worker cache; nothing a child does is sent back.

![C4 container view for count to music](diagrams/c4-container.png)

### Components

`CountToMusicPage` composes `BeatFigureComponent` for presentation and calls `beatRules` for every decision. The page is the only part that injects tokens; the rules hold no Angular dependency.

![C4 component view for count to music](diagrams/c4-component.png)

### Class structure

`BeatState` is the value the rules transform; `CountToMusicPage` holds it in a signal and passes it to `BeatFigureComponent`.

![Class diagram for count to music](diagrams/class.png)

### Play, pause and resume the beat

Each beat advances the number, speaks it and pulses. Pause stops music and numbers within 200 ms; resume continues from the same number.

![Sequence for play, pause and resume the beat](diagrams/sequence-beat-pause-resume.png)

## Open questions

- **Loudness (`L2-009` #5).** The recordings are placeholder silences; measuring −16 LUFS and the 2 LU match waits for the real recordings and a content check that measures them.
- **1 to 20.** Decided by the repository owner (issue #284, ADR 0036): a dance counts 1 to 20. Whether a child may also choose a shorter dance to 10 is not decided; nothing in the mocks draws such a choice.
