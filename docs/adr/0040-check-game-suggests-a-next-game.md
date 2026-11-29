# 0040: The check game's results suggest a next game, and Try it opens it

**Status:** Accepted (issue #276); amends ADR 0027 #1 (the results' recommendation comes back) and #6 (Try it also counts as practised)

## Context

The prototype's Progress Check results said “You’re ready for vowel teams — like oa in
“boat.”” and offered Try it (Chunky, ink, with an arrow) beside Home; Try it opened Sound it
out at "boat". `docs/ui-inventory.md` lists both as missing, and its App shell section says
“Progress Check "Try it" opens the suggested game”. Journey 23 (ADR 0027 #1) took the
recommendation away with the stars, so `results.html` had only Home, while `docs/mocks/README.md`
and the alignment log still described Try it. The repository owner asked, in issue #276, for
one suggested next game, spoken and shown, and one large Try it that opens it.

Issue #276 also says the wrong answer stays as `retry.html` drew it at the time, a hint with
Try again. Issue #281 (ADR 0039), built just before, replaced that with “Good try! On to the
next one.” and Next. ADR 0039 is the later decision of the owner and is kept; nothing here
changes how a question is answered.

`AGENTS.md` leaves undecided which numbers, sounds and words the activities cover and in what
order, so a suggestion cannot name a sound such as the vowel team "oa".

## Decision

1. **A game, not a sound.** The results suggest one activity by its name, and Try it opens
   that activity's own route at its start. The prototype's "vowel teams, like oa in boat"
   would decide an order of sounds; it is not drawn.
2. **The rule is pure, in `@pibbo/domain`** (`nextGame(asked, right, activities)`), given only
   the ids asked and the ids answered right in this check:
   - with something missed, the first activity in Home's order whose question was missed,
     said as “Let’s practise” and its name;
   - with nothing missed, the first activity in Home's order that was not asked, said as
     “You’re ready for” and its name;
   - with neither (every activity asked and right), nothing is suggested and Home stands alone.
   With today's content at most 8 of 15 activities are asked, so the last case cannot occur.
3. **Home's order is a stand-in**, as the first lesson is (ADR 0027 #4): it is the cast of the
   mock, not a decision about what Pibbo teaches next. A lesson order, when the owner decides
   one, replaces it in that one function.
4. **Spoken and shown in the order met.** The line sits under the title (`.results__next`, the
   name in `.results__game`); Pibbo says the title, then the lead line and the activity's own
   name recording, then each earned picture. The two lead lines are content
   (`CHECK_GAME.practise`, `CHECK_GAME.ready`) with placeholder recordings
   (`check/lets-practise.wav`, `check/youre-ready-for.wav`), as for every line (ADR 0008).
5. **Try it** is the second action in `.results__actions`, before Home: Chunky ink with an
   arrow, 60 px tall and 16 px from Home at every width. `pb-earned-pictures` takes the
   suggestion as an input and emits `tryIt`; the page stops the sound, records the activity
   under `pibbo:practised` as Home does (so the next check may ask about it) and navigates to
   its path. The activity's own leave returns Home, as from Home.
6. **Nothing scored.** The rule takes no count of misses and the screen shows none; a missed
   game is offered as something to play, never marked.

## Consequences

The child always has a next step after the check, chosen from what they just did. The
initial bundle does not grow: the rule and the two lines load with the lazy check-game route,
and the suggested game loads only when Try it is touched. When a lesson order is decided,
only `nextGame` changes. Requirement `L2-040`.
