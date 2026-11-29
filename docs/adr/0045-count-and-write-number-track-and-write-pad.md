# 0045: Count and write to 20: the number track and a forgiving write pad

**Status:** Accepted (issue #280, decided by the repository owner); reverses audit resolutions
#51, #85, #86, #87, #88, #89, #94, #95, #97, #99, #100 and #101, and keeps #90 and #96 with new
reasons; supersedes ADR 0009 #1, #5 and #6 and the ten-frames of `L2-003`; amends ADR 0009 #2
to #4 and #7

## Context

`docs/ui-inventory.md` (Count and Write to 20) lists the prototype's design, which journey 5
replaced with ten-frames of toys and a digit pad (ADR 0009, `docs/mocks/README.md`): a number
track from 1 to 20 with done, next, later and target "?" cells; the target cell showing the
written numeral; a write pad with a baseline, the numeral dotted, finger strokes and the pad
dimmed until the writing; a Clear pill; "Count along! Tap N." and "What comes next? Write 14.";
"14! Lovely writing."; the strokes cleared on a retry; a target from 2 to 20 and "to 20" in the
title. In issue #280 the repository owner asked for that design back. Writing by finger is a
drag, which `AGENTS.md` bans when it must be precise (*Touch is a tap*), so the owner asked for
a pad that accepts rough strokes, a forgiving recognition rule, and a decision on whether the
digit pad stays as a fallback. All data is sample data; there is no real child data.

## Decision

1. **The mocks first (`count-and-write/*`).** Nine states: `start` and `counting` (the track,
   the next number ringed), `default` (the pad waits for 14), `written`, `retry`, `correct`,
   `modelled`, and `keys` and `hint` for the fallback. The design system's ten-frames give way
   to `.track` and `.write-pad`; `L2-003` and `L2-004` were rewritten to match.
2. **Counting along the track.** Only the next number takes a touch and says its number; a done
   number, a later one and the target take none, so one touch is one number. The prompt names
   the next number ("Count along! Tap 7."): it is spoken when the round opens and on Hear it
   again, and each touch says its own number, so the words shown are always what was last
   asked. After the number before the target Pibbo says "What comes next? Write 14."
3. **The target is content: 2 to 20.** `COUNT_AND_WRITE.numbers` lists 2 to 20, as the
   prototype did. The check game's Count and write question draws from the same list.
4. **The write pad.** It shows the numeral dotted on a baseline (the outline is the same data the
   rule reads, so what is drawn is what is checked) and the child's strokes. It takes one
   finger at a time: while one is drawing, another finger or a contact wider than a fingertip
   (the tap rule's palm size) draws nothing. A mouse draws as a finger does. Strokes are
   points in the pad's own 200 x 120 space, kept in the round, so Clear, a retry and the next
   round all start from a clean pad.
5. **A forgiving rule, pure and in `domain`.** `recogniseNumeral(strokes, target)` takes only the
   stroke points and the target. It first moves and sizes the ink, keeping its proportions, so
   its box is centred on the outline's box and as tall (ink under 10 units tall is left as it
   is), so a numeral written beside the dots, or smaller or larger, still counts. It then
   resamples the outline and the ink every 3 units and accepts when every digit is mostly
   covered (85 % of its outline within 8 units, a tenth of a digit's height, of some ink) and
   most of the ink (60 %) lies within 12 units of the outline. The order, direction and number
   of strokes do not matter, nor does a wobble. A scribble, a dot, part of the numeral, nothing,
   or a look-alike (3 for 8, 5 for 6, 2 for 3, 11 for 14) is refused. The thresholds are named
   constants with unit tests.
6. **Feedback.** Right: the target cell fills with the numeral, "fourteen" then "Lovely
   writing." is spoken, and "14! Lovely writing." is shown for at most 1.5 s, never blocking
   Next (`L2-026` #3). Wrong: the strokes clear and Pibbo says "Try again. Follow the dots."
   (the hint, `L2-026` #1); nothing counted is taken away. The third wrong answer is modelled:
   the numeral is drawn solid over the dots and "This is 14." is said (`L2-026` #2).
7. **The digit pad stays, as a tap-only fallback.** A 60 px keypad button beside Clear swaps the
   write pad for the number keys of ADR 0009 (two boxes, Clear, a third digit ignored, the hint
   that lights the right keys), and a pencil swaps back. It is always there while writing, so a
   child who cannot draw, and anyone on a keyboard or a switch, is never blocked; the round
   remembers what was written on each.
8. **Layout.** Track cells are 60 px, 6 px apart: five columns on a phone (four below 22.5rem,
   where five do not fit), ten from 48rem and on a phone on its side, and five at 80 px beside the
   pad from 64rem, where the pad waits dimmed while the child counts. Below 64rem the pad appears
   only for the writing, so one thing is asked at a time, and the track shrinks to a strip that
   takes no touches.
9. **Words.** The game's own title is "Count and write to 20"; Home, the lesson and the check
   game still name it "Count and write", whose recording is unchanged. New placeholder
   recordings: "Count along! Tap", "What comes next? Write", "Lovely writing.", "Try again.
   Follow the dots." and "This is", each followed by a number's recording where the words need
   one. "Write how many." is no longer said.
10. **Components.** `pb-number-track` and `pb-write-pad` are presentation (inputs and outputs);
    `pb-tenframes` is removed. The pad keeps the stroke being drawn as its own state and emits it
    when the finger lifts; the round holds the strokes.

## Consequences

The prototype's tracing practice is built, without a precise drag and without blocking anyone
who cannot draw. The rule compares the shape with the one numeral asked for; it is not
handwriting recognition, and a few close shapes (16 for 18) still pass, which a tracing practice
can bear. The thresholds may want tuning once children use the pad; they are in one place with
their tests. The initial bundle
does not grow: everything is in the lazy Count and write route. Which numbers Count covers
beyond this 2 to 20, and in what order, is still undecided.
