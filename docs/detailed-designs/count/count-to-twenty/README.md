# Count to twenty and write the numeral

## Overview

This activity, *Count and write to 20* (*Count and write* on Home), has the child count along a *number track* from 1 to 20, one touch for each number, up to the number before a target from 2 to 20, then write the target on a *write pad* with a finger (ADR 0045). The *number keys* stay as a tap-only fallback, so writing never blocks a child.

- **number track**: the numbers 1 to 20 as cells: done (filled), next (ringed, the only one that takes a touch), later (faint) and the target ("?", then the written numeral)
- **write pad**: a surface 200 x 120 units with a baseline and the target numeral dotted; the child's strokes are drawn over it, one finger at a time
- **stroke**: the points one finger or mouse drew from touching down to lifting, in pad units
- **recognition**: the pure rule that decides whether strokes write the target, forgivingly: any order, direction or number of strokes, close to the dots
- **number keys**: the digit pad of ADR 0009: two boxes, Clear and ten 60 px keys, a third digit ignored

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts, types and tokens in `@pibbo/api`. The mocks are `docs/mocks/pages/count-and-write/` (`start`, `counting`, `default`, `written`, `retry`, `correct`, `modelled`, `keys`, `hint`); ADR 0045 records the decisions and keeps parts of ADR 0009.

- **`CountAndWrite`**: route component in `pibbo` at `/count/write`, loaded by `loadComponent` when the child chooses the activity. It asks the rules for each round, plays recordings through `AUDIO_PLAYER` (an instruction, then a number's recording where the words need one), sets the praise and hint timers through `CLOCK` and hands state to the presentation components. Its state goes when the child leaves.
- **`NumberTrack`**: presentation component in `@pibbo/components` (`pb-number-track`). It takes the target, how many are counted, whether the target shows its numeral and whether it is done, and emits `touched` with a number; only the next number is enabled. While the child writes it is `small` and takes no touches.
- **`WritePad`**: presentation component (`pb-write-pad`). It takes the outline, the strokes, `idle`, `locked` and `model`, draws them in an SVG with `preserveAspectRatio="none"` and an aspect ratio of 5:3, and emits `stroked` (a finished stroke in pad units), `cleared` and `keys`. It keeps the stroke being drawn as its own state, follows one pointer at a time, and ignores a contact wider than `PALM_SIZE_PX`. Its listeners are template bindings, released with the view.
- **`DigitPad`**: presentation component (`pb-digit-pad`), the fallback: two boxes, Clear, ten digit keys and, when `switchable`, a pencil that emits `pad`. The key Pibbo lights in a hint is `lit`.
- **`CountAndWriteRound`**: immutable round state in `@pibbo/domain/counting`: `phase` (`counting`, `writing`, `hinting`, `right`, `modelled`), `target`, `reached`, `mode` (`pad` or `keys`), `strokes`, `written` and `wrong`; every transition returns a new value.
- **Round rules**: pure functions beside it (`startCountAndWriteRound`, `countNumber`, `addStroke`, `clearStrokes`, `useKeys`, `usePad`, `writeDigit`, `clearDigits`, `checkNumeral`, `hintDone`, `targetShown`), with unit tests. The injected `RandomSource` picks the target. Wrong answers follow `answerOutcome` (`L2-026`): on the pad a wrong numeral clears the strokes and the child writes again; on the keys Pibbo first lights the right keys (`hinting`).
- **`numeralOutline` and `DIGIT_GLYPHS`**: data in `@pibbo/domain/counting`: each digit as polylines in a 50 x 80 box, laid out centred on the pad's baseline. The pad draws this outline and the rule reads it, so what is shown is what is checked.
- **`recogniseNumeral`**: the pure rule (`recognise-numeral.ts`), with unit tests. It moves and sizes the ink, keeping its proportions, onto the outline's box (so a numeral beside the dots or of another size counts), then resamples the outline and the ink every 3 units; a digit is covered when at least 85 % of its outline points lie within 8 units of ink, and the strokes are near when at least 60 % of the ink lies within 12 units of the outline. Every digit covered and the ink near: the numeral is written.
- **`COUNT_AND_WRITE`**: content in `@pibbo/domain`: the targets (2 to 20), the instructions and their recordings. The check game's Count and write question draws from the same targets.
- **`AudioPlayer`**: contract in `@pibbo/api` bound to `AUDIO_PLAYER`. Playing a recording stops the one before it; a recording that cannot play resolves as `unavailable` and the screen already shows the text.

Nothing is fetched from anywhere but Pibbo's own origin, and nothing a child does leaves the device. There is no backend.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-003` | `L1-002` | Count along the number track. The child counts along a number track from 1 to 20 up to the number before the target, then is asked to write the target. |
| `L2-004` | `L1-002` | Write the numeral. The child writes the numeral with a finger on a write pad; rough strokes are enough, and the number keys stay as a tap-only fallback. |

Acceptance criteria of `L2-003` (Count along the number track):

1. Given a round whose target is 14 on a 360 x 640 px viewport, when it is shown, then the track's 20 numbers are visible without scrolling in five columns, each at least 60 x 60 px and clear of its neighbours; 1 is next (ringed, the only number that takes a touch), 2 to 13 and 15 to 20 are later, 14 is the target "?", and "Count along! Tap 1." is shown and spoken.
2. Given 1 to 6 counted, when the child touches 7, then "seven" is spoken, 7 is done, 8 is next and the prompt shows "Count along! Tap 8."; touching a done number, a later number or the target changes nothing and says nothing.
3. Given 1 to 13 counted, when the count reaches 13, then "thirteen" is spoken, then "What comes next? Write 14." is shown and spoken, the track takes no more touches and the write pad takes strokes.
4. Given a width of 64rem or more, when the round is shown, then the track and the write pad sit side by side and the pad is dimmed and takes no strokes until the writing; below 64rem the pad appears only for the writing and the track shrinks to a strip, so nothing scrolls at any width.

Acceptance criteria of `L2-004` (Write the numeral):

1. Given the child is writing 14, when they draw on the pad, then each stroke is shown, the target cell shows 14, a Clear pill appears and Check takes a touch; Clear removes every stroke.
2. Given strokes that make 14 roughly (in any order, in either direction, in any number of strokes, a little off the dots, beside them, or smaller or larger), when the child touches Check, then "fourteen" and "Lovely writing." are spoken, "14! Lovely writing." is shown with Next, and the target cell is filled.
3. Given strokes that do not make 14 (a scribble, only the 1, or nothing near the dots), when the child touches Check, then the strokes clear, "Try again. Follow the dots." is shown and spoken, nothing counted is taken away and the child writes again; the third wrong answer is modelled: Pibbo's 14 is drawn over the dots and "This is 14." is shown and spoken, with Next.
4. Given a finger already drawing, when a second finger or a resting palm touches the pad, then it draws nothing.
5. Given the child is writing, when they touch the number keys button, then the number keys replace the pad: each key says its digit and fills the next of two boxes, a third digit is ignored, Clear empties the boxes, and the pencil goes back to the pad; 1 then 4 and Check is accepted, and 4 then 1 clears the boxes while Pibbo lights 1 then 4, saying each, before the child writes again.
6. Given only a keyboard, when the child plays a round, then they can count along the track and write the numeral with the number keys.
7. Given the recognition rule, when it is unit tested, then it accepts the target's own outline, an offset or wobbly trace of it and a trace drawn in another order or direction, and one beside the dots or of another size, and refuses no strokes, a scribble over the pad, a stray dot, part of the numeral and a look-alike numeral.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for count to twenty and write the numeral](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application in the browser. Its pictures and recordings are bundled and served from Pibbo's own origin; nothing a child does is sent anywhere.

![C4 container view for count to twenty and write the numeral](diagrams/c4-container.png)

### Components

`CountAndWrite` composes `NumberTrack`, `WritePad` and `DigitPad` for presentation and calls the round rules for every decision, including `recogniseNumeral` through `checkNumeral`. The page is the only part that injects tokens; the rules hold no Angular dependency.

![C4 component view for count to twenty and write the numeral](diagrams/c4-component.png)

### Class structure

`CountAndWriteRound` is the value the rules transform; `CountAndWrite` holds it in a signal and passes it to `NumberTrack`, `WritePad` and `DigitPad`. `Stroke` and `PadPoint` are types in `@pibbo/api`, so the pad can emit them without depending on `domain`.

![Class diagram for count to twenty and write the numeral](diagrams/class.png)

### Count along and write on the pad

Each touch of the next number counts it; after the number before the target Pibbo asks for the target. Strokes are kept in the round; Check reads them with `recogniseNumeral`. A wrong numeral clears the strokes; the third is modelled.

![Sequence for count along and write on the pad](diagrams/sequence-write-on-pad.png)

### Write the numeral with the number keys

The fallback. The boxes take at most two digits and Check checks them; a wrong numeral clears the boxes and Pibbo lights the right keys in turn as a hint.

![Sequence for write the numeral with the number keys](diagrams/sequence-write-numeral.png)

## Open questions

- The PNG renders of the diagrams predate issue #280; the `.puml` sources are current. Re-render them when PlantUML is to hand.
- The recognition thresholds (8 and 12 units, 85 % and 60 %) are a first guess at "forgiving"; they may want tuning once children use the pad (ADR 0045).
- Which numbers Count covers beyond this 2 to 20, and in what order, is not decided.
