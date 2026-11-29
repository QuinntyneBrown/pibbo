# 0043: Stars come back, for effort only, kept on the device and never taken away

**Status:** Accepted (issue #278, decided by the repository owner); reverses audit resolutions
#33 and #43; supersedes ADR 0026 #2 (the done state earns no star) and the stars retired by ADR
0027 #1; amends ADR 0028 #1 (what the device keeps)

## Context

The prototype drew stars: a star total on Home ("26"), three stars on each game card filled by
progress, "Lesson done! You earned a star." at the end of a guided lesson, and three stars a game
in the check results. `docs/ui-inventory.md` lists all four as missing. Earlier decisions took
them away as scores: journey 2 drew Home with no stars (ADR 0006, audit #33 and #43), ADR 0026
#2 made the lesson's done state say "Lesson done! You played every game.", and ADR 0027 retired
the star rating with the check's score.

In issue #278 the repository owner asked for the stars back, counting effort and practice only:
a wrong answer never removes a star, nothing is ever lost, so the rule in `AGENTS.md` that a wrong
answer is "a chance to try again: nothing is lost, taken away or shamed" still holds. Stars are
kept on the device only (ADR 0028). All data is sample data; there is no real child data.

## Decision

1. **A game earns a star each time it is finished, up to three.** Finishing is touching Next
   after a game's last round, whether the game was opened from Home, from a lesson's path or from
   the check's Try it. Right or wrong answers do not matter: every round of a game ends, so a
   finish is effort, never correctness. Leaving early earns nothing and takes nothing away. The
   check game earns no star of its own: it is not a game card.
2. **A lesson earns one star when it is done.** When the last step of a guided lesson is
   finished, the path shows done, "Lesson done! You earned a star." is spoken and shown with a
   star (a new recording replaces "You played every game."), and that lesson's star is kept.
   Finishing it again earns no second one. ADR 0026 #2 is superseded.
3. **A star is never taken away.** Nothing in play lowers a count: the rule that adds a star only
   ever adds, a game at three stays at three, and a stored value that is missing or damaged counts
   as no stars rather than as a loss to act on. Only a grown-up's Clear progress, behind the gate
   (ADR 0029), erases stars with the rest of what the device keeps; that is the grown-up starting
   the device afresh, not a consequence of anything a child did.
4. **Rules in `@pibbo/domain/storage`, kept under `pibbo:stars`.** `stars.ts` holds pure
   functions: `readStars(value, games, lessons)` returns each known game's stars (0 to 3) and the
   lessons done, `earnGameStar` and `earnLessonStar` return what to keep next, and `starTotal`
   adds them up. What is kept is `{ version: 1, games: { <activity id>: 1 to 3 }, lessons: [<lesson
   id>] }`; anything else, an unknown id, a count that is not a whole number from 1 to 3 or another
   version, counts as absent. It is read and written through the existing `PROGRESS_STORE`, so no
   new token is bound and nothing is added to `app.config.ts`.
5. **Where the star is earned, without growing the initial bundle.** `RouterActivityExit.finish`
   already returns a lesson's game to its path with `?finished=<step>`; a game opened from Home now
   returns Home with `?group=<group>&finished=<its path>`. Home (lazy) and the guided lesson (lazy)
   earn the star from that parameter and then replace the address without it, so a reload, or
   coming back to the page, never earns it twice. The rules load with those lazy routes only.
6. **Where stars are shown.** Each game card on Home has three small stars at the foot of its
   picture, under the glyph, so the card is no taller (`pb-stars` in `.game-card__stars`, read
   after the name; More has none); the stars pill (`pb-star-pill`,
   `.pill--stars`) under Home's top bar shows the total of every game and lesson star, before the
   child pill, and is not drawn while the total is 0; the lesson's done line has one star; and the
   check results draw each earned picture's three stars (`.skills__stars`), read from the same
   store. `pb-stars` is a presentation piece (inputs `count` and `size`) for the lesson card that
   issue #279 restores.
7. **Shown, and said to a screen reader.** Stars and the pill are labels like the child pill
   (ADR 0041 #3): they take no touch and play no recording. Each star row is `role="img"` named
   "2 of 3 stars", read after the game's name, and the pill is named "13 stars". The lesson's
   star is said by its line. A lit star differs from an unlit one by fill and outline, so colour
   is not the only sign. There is no score: stars are never compared with anyone and never
   count right answers.

## Consequences

`L2-042` holds the behaviour; `L2-022` #5, `L2-023` #3 and `L2-024` point to it, and `L1-021` and
`L1-025` name stars as effort kept on the device. The store keeps one more thing, a count capped
at three per game, which ADR 0028 #1's "no count" now allows for stars alone. Home's game cards
are no taller: the stars sit in the glyph band. The star pill, like the child pill (ADR 0041),
adds a row under the top bar once a star is earned; on a phone upright that row can push the
last row of pictures below the fold, as the child pill already does. Fitting both pills into the
top bar is left to the lesson card's rework (issue #279); a fresh device, with no star and no
name, still fits every phone with nothing to scroll (`L2-024` #3). The
initial bundle grows only by the `finished` parameter in `RouterActivityExit`. A browser that
clears its storage forgets the stars, as it forgets progress.
