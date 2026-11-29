# 0036: Counting dance counts 1 to 20, in rows of ten

**Status:** Accepted (issue #284); amends ADR 0014 #1 and reverses audit resolution #149

## Context

ADR 0014 #1 kept Counting dance to 1 to 10, as the mocks drew it, and audit resolution #149
(`docs/mocks/audit-resolutions.md`) recorded that departure: which numbers the dance covers was
content not yet decided. `docs/ui-inventory.md` lists the prototype's dance as counting up to 20,
with beats above 10. `AGENTS.md` leaves which numbers an activity covers undecided and never
decided in code; the repository owner has now decided, through the inventory and issue #284,
that the dance counts to 20. A row of twenty 48 px numbers does not fit one line, and on a phone
the row of ten already wrapped where it fell.

## Decision

1. **The owner's decision, recorded here.** A dance counts 1 to 20 (`COUNTING_DANCE.last`, data
   in `counting-dance-content.json`). One dance still makes one play; it ends with "You danced
   all the way to 20!" and Next. Nothing else about coverage or order is decided. Audit
   resolution #149 is reversed.
2. **One recording a beat, for every number.** Beats 11 to 20 have their own recordings
   (`/recordings/dance/11.wav` to `20.wav`, placeholder silences as in ADR 0014 #9), and
   `tools/content/check-content.mjs` now checks that every beat from 1 to the last, the two
   lines and the last number's praise have a recording before every build. The page preloads
   every beat of the dance, not a fixed ten.
3. **Rows of ten.** The row of numbers is a grid of ten columns, so 11 sits under 1 and the tens
   line up: two rows on a tablet, desktop and a phone on its side. On a phone upright it is four
   rows of five. On a short phone upright (320 × 568) Pibbo sits above the numeral, beside the
   rows, so the controls stay above the answer bar with nothing to scroll. The row is named
   "Numbers 1 to 20".
4. **The check game follows.** Its "What comes next?" question for the dance draws from the
   dance's numbers (ADR 0027), so it now asks within 1 to 20, choices included; every number to
   20 is already recorded.

## Consequences

A dance is twice as long: 18 s at Slow, 12 s at Fast. The child can pause at any number and
keep dancing, as before. The design's open question on 1 to 20 is closed.
