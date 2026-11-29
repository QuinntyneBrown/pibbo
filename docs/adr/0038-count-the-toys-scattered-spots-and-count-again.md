# 0038: Count the toys: scattered spots, and "count them again" starts the count afresh

**Status:** Accepted (issue #282); amends ADR 0007 #1, #2 and #4, and reverses audit resolutions #79 and #76

## Context

ADR 0007 #1 reconciled the Count the toys mocks with `L2-002` and `L2-026`: the prototype's
retry, "Hmm, let’s count them again.", cleared the stamps so the child counted again from one,
and journey 3 replaced it with Pibbo counting the toys aloud, lighting each in turn, beside
"Let’s count them together." It also replaced the prototype's scattered toys, whose spots
overlapped on a phone, with one toy per cell of a 4 x 3 grid. Audit resolutions #79 and #76
(`docs/mocks/audit-resolutions.md`) recorded both as departures. `docs/ui-inventory.md` lists
the prototype's scattered toys and its retry line, and the repository owner has now asked, in
issue #282, for both again, with two conditions: the spots keep each toy at least 60 px and
clear of its neighbours at every width, and the reset is a fresh try, not a loss.

## Decision

1. **The owner's decision, recorded here.** The toys lie scattered at fixed spots and a wrong
   answer starts the count afresh. Audit resolutions #79 and #76 are reversed for this screen.
2. **Ten fixed spots, data in `@pibbo/domain/counting`** (`RUG_SPOTS`, each the centre of a toy
   as a share of the rug's width and height). A toy is at most 22% of the rug's width and 32% of
   its height (a fifth of a 16:10 rug, or 22% of a 4:3 one), and any two spots are at least that
   far apart plus a gap on one axis, so no two toys overlap and none leaves the rug; a unit test
   proves it. A round of n toys takes the first n spots of a fixed order (`SPOT_FILL`), so any
   count looks scattered, and lists them in reading order, so a screen reader and the keyboard
   meet them top to bottom, left to right. Placement no longer uses the random source; the
   random source still picks the number and the toys (amends ADR 0007 #4). The stylesheet's
   `rug__toy--0` to `--9` classes place each spot, as the mock's do: no style is set inline.
3. **A wider rug keeps its toys apart.** From 40rem the mock's rug is 16:10 and its toys a fifth
   of it, at least 60 px: the rug is now at least 18.75rem wide there, so three toys stacked in a
   column never overlap. The product's rug stays 4:3, its toys 22% of a rug at least 17rem wide.
4. **A wrong answer is a fresh count** (amends ADR 0007 #1 and #2, `L2-002` #2). Pibbo says
   "Hmm, let’s count them again.", shown in the answer bar beside a disabled Check, and looks
   puzzled, not sad. The badges clear, the tally returns to 0, the numerals go and the toys take
   touches again; the round, its step on the progress bar, any star and the count of wrong
   answers stay. Counting every toy again offers the numerals again, with none chosen. Pibbo no
   longer counts aloud for the child, so `recounting`, `recountDone` and the highlighted toy go.
5. **It is still a hint before the next try** (`L2-026` #1). The stamps are the child's count in
   progress, not something earned, so clearing them takes nothing earned away; the spoken and
   shown line, and counting each toy again, one touch one number, is the help before the child
   chooses again. The third wrong answer is still modelled (`L2-026` #2), with the toys counted.
6. **The check game keeps "Let’s count them together."** as its how-many hint (ADR 0027): it has
   no rug to count again. The new line has its own recording, `count/count-again.wav`.

## Consequences

The round's state machine is smaller: `checkAnswer` returns a round that is counting again, or
modelled, or right. Specs no longer wait for a recount: after a wrong answer they count the toys
again. A round asks at most 10 (`L2-001`), so ten spots are enough; a larger number needs more
spots and a new proof.
