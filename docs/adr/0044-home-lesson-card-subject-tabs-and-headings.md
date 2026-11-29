# 0044: Home leads with the lesson card, and pages its games by heading

**Status:** Accepted (issue #279, decided by the repository owner); reverses audit resolutions
#17, #35, #36, #39, #40 and #44, and keeps #21, #24, #25 and #53 with reasons; supersedes the
Lesson picture of ADR 0026 (Home's own picture of the lesson) and the More picture of ADR 0014
and `L2-024` #7; amends ADR 0041 and ADR 0043 (where the pills sit)

## Context

`docs/ui-inventory.md` (Home · Choose a Game) lists what the prototype's Home had and the mocks
had replaced: a lesson card for the chosen subject (greeting, title, step dots, Start or Keep
going, a happy Pibbo), a lesson and check row, subject tabs "Reading" and "Counting", group
headings (Letters, Sounds into words, Words and sentences; Counting, Numbers) and 14 Reading and
7 Counting tiles. Journeys 2 and 22 had drawn two group pictures, a Lesson picture beside the
wordmark, one heading, and five activities a screen with More. Issue #277 deferred the greeting
"Hi Maya! Today's lesson" to this change, and issue #278 left a known problem: with stars or a
name, the pill row under the top bar made Home scroll on a phone upright.

In issue #279 the repository owner asked for the lesson card, the row, the tabs, the headings and
the full game lists back, with every target 60 px, everything said and shown, and nothing
scrolling under the fold; where the games would not fit, the mock decides how Home pages. All
data is sample data; there is no real child data.

## Decision

1. **Layout, from the mocks (`home/*`).** The top bar holds the wordmark, the star and child
   pills, and the grown-up entry alone in the far corner. Under it come the subject tabs, then the
   chosen group's lesson card, then that group's headings and the pressed heading's games. The
   check card sits beside the lesson card, narrow, from 48rem; on a phone it sits beside the
   tabs, as tall as they are; on a phone on its side the lesson and check card make a column
   beside the tabs and games. The tabs always come first, so on the first visit (no group chosen,
   nothing spoken, `L2-024` #6 unchanged) choosing a group moves nothing the child can touch.
2. **The pills move into the top bar** (amends ADR 0041 and ADR 0043 #6). They are labels and
   take no room under the bar, which is what made Home scroll. A long name ends in an ellipsis
   (a screen reader hears it whole); below 24rem the child pill shows the initial only.
3. **Subject tabs "Counting" and "Reading".** They are the group switch (`pb-group-switch`,
   `aria-pressed`, the glyph and a tick, so colour is not the only sign), with the groups' names
   changed in the catalogue. The order stays Count then Read (audit #37 is not reversed). Their
   recordings keep their paths (`/recordings/home/count.wav`, `read.wav`) and now say "Counting"
   and "Reading".
4. **The lesson card** (`pb-lesson-card`, in `components`). Berry for Reading, sky for Counting.
   The greeting "Today's lesson" ("Hi Maya! Today's lesson" with a name, ADR 0041) and the
   lesson title are one button that speaks "Today's lesson" and then the title: the name is
   shown only. One dot per step of the lesson: done (long, lit), current (long, white), later
   (short, faint), named "2 of 5 games done". The Chunky reads "Start" with no step done and
   "Keep going" otherwise, speaks its word and opens the lesson where the child left off (the
   lesson's own place, ADR 0026); a missing or damaged place counts as none done. Pibbo, 150 px,
   sits at the card's end from 48rem and is hidden on a phone. "Today's lesson", "Start" and
   "Keep going" are recorded lines of the lesson content (replacing the "Lesson" picture's line)
   and checked by `check-content.mjs`. The rule that turns a kept place into steps done is
   `lessonProgress` in `domain/lessons`, unit tested.
5. **Headings page the games** (supersedes More). Every activity in the catalogue names its
   heading, and the catalogue lists the headings of each group in order: content, not a rule,
   like the order of the games. Home shows the chosen group's headings as a second switch
   (`pb-heading-switch`: a glyph and a name, spoken when touched, the pressed one filled,
   outlined and ticked) and only the pressed heading's games, 2 columns on a phone, 3 on a
   tablet and 5 on a desktop (4 on a phone on its side). This is the mock's answer to "where
   the games would not fit": a heading never holds more than one screen, the headings are the
   pictures and words the owner asked for, and they replace More, so there is no picture that
   stands for nothing the child can name. The first heading is pressed when a group is chosen;
   the address keeps it (`?group=read&heading=letters`).
6. **Coming back finds the game's heading.** A game opened from Home returns with its group
   (`RouterActivityExit`, unchanged, so the initial bundle does not grow): finishing carries
   `?finished=<path>` (ADR 0043), and leaving is read from the router's previous navigation;
   Home presses the heading holding that game.
7. **Only games that exist** (audit #21, #24, #25 kept). The prototype's 14 Reading tiles
   include six Sound it out journeys (ship, stop, cape, boat, night, sunset); these are words
   inside Sound it out, which cannot yet be opened at one, so a tile for each would open the
   same game. Home lists the 8 Reading and 7 Counting games that exist under their headings;
   a journey that makes one of those words its own game adds its tile (ADR 0006 still holds).
8. **The hidden h1 stays** (audit #53 kept): the first visit has no lesson card, so
   "Choose an activity" still names the screen; the lesson card is a region named by its title.
9. **Nothing scrolls.** At a phone upright (412 x 839), on its side (839 x 412 and 844 x 390),
   a tablet and a desktop (1280 x 720), every group and heading fits; Pixel 7 and the desktop are
   checked by the behaviour specs. The shortest phones (below about 740 px upright, 640 x 360 on
   the side) are drawn as compact as the 60 px targets allow and may still scroll by a little
   with the longest heading; that is recorded in the mocks rather than shrinking targets.

## Consequences

- Home's code stays in its lazy route; the lesson card, heading switch and the lesson rules load
  with Home only. `RouterActivityExit` and `app.config.ts` are untouched.
- `activityScreen`, `moreFor` and `ACTIVITIES_PER_SCREEN` go, with the More recording and the
  Lesson picture's recording; every spec that reached a game through More now touches its
  heading.
- The check game's "Home's order" (ADR 0040) stays the catalogue's order; the headings group the
  same games and do not reorder the catalogue.
