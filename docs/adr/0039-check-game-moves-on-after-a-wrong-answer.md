# 0039: The check game moves on after a wrong answer: "Good try! On to the next one."

**Status:** Accepted (issue #281); amends ADR 0027 #1 and reverses its redraw of the
`progress-check` `retry` state; `L2-023` #2 departs from `L2-026` #1 and #2 for the check game

## Context

The prototype's Progress Check said "Good try! On to the next one." after a wrong answer, beside
a Try again button that went on to the next question. `docs/ui-inventory.md` (Progress Check,
States drawn) lists it: "Wrong: “Good try! On to the next one.” (moves on; nothing repeated)".
Journey 23 (ADR 0027 #1) redrew the mock so that the check game followed the retry rule every
activity shares (`L2-026`): a hint and Try again on the same question, and after the third miss
a `model` state with the right choice ticked and said. No row of
`docs/mocks/audit-resolutions.md` covers the check game's retry; the departure was that redraw,
recorded only in ADR 0027 #1 and `L2-023` #2. The code in `pages/check-game` and
`@pibbo/domain/rounds/check-round` followed it. The repository owner has asked, in issue #281,
for the inventory's behaviour: the wrong answer is praised for effort and the check goes on.

## Decision

1. **The owner's decision, recorded here.** In the check game a wrong answer is not tried again.
   ADR 0027 #1's hint, Try again and `model` state are reversed for this screen; the mock's
   `retry` state is redrawn and `model` is gone.
2. **One answer per question.** After Check, a wrong choice ends the question: "Good try! On to
   the next one." is spoken and shown in the lilac answer bar with Next (the answer bar's `model`
   kind, `.answer-bar--model`), the choice made stays pressed, every choice is locked, and Pibbo
   looks puzzled (`oh`), never sad. Next goes on exactly as it does after a right answer, and
   after the last question to the results. No answer is ticked or said: the check asks what the
   child can do now, and the activity itself teaches it.
3. **Nothing is lost.** A question answered wrong earns nothing, as one answered only by Pibbo
   did before; nothing earned in this check or before is taken away, and no miss is counted,
   kept or shown (`L2-023` #1 and #3 are unchanged).
4. **The rule is pure, in `@pibbo/domain`.** `checkQuestionRound` gives `right` or `wrong`, each
   over; `tryCheckAgain` and the count of misses go. A check question no longer carries a hint
   or the recordings that say its answer, so `CheckQuestion.hint` and `answerSpoken` go from the
   contract, and the check game's hint lines and "Here is the answer." go from its content with
   their recordings. `pb-check-question` loses its `right` input and tick, which only the
   modelled answer used. Count the toys' "Let’s count them together." line was the check game's
   how-many hint only (ADR 0038 #6), so it and its recording go too.
5. **The new line is content** (`CHECK_GAME.goodTry`), with its own recording,
   `check/good-try.wav`, a placeholder as for every line (ADR 0008).
6. **Every other activity keeps `L2-026`**: a hint before another try, and the answer modelled
   after the third miss. Only the check game, which looks at what a child can already do,
   moves on.

## Consequences

A child who misses a check question is not held on it; the check is shorter and the results
are a truer picture of what the child can do on a first try. Specs that earned a question by
trying each choice in turn now choose the right one first, worked out from what is shown.
Issue #276 adds a next-game suggestion to the results; nothing here constrains it.
