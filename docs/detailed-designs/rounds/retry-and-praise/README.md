# Retry and praise

## Overview

These are the round rules every activity shares except the check game, which moves on after a wrong answer (`L2-023` #2, ADR 0039). A wrong answer removes nothing, plays no harsh sound and gives a *hint* before the child tries again. After three wrong answers in one round, Pibbo *models* the correct answer and the round completes. Praise lasts no more than 1.5 s and never blocks a touch on the next control.

- **hint** — shown and spoken help that points toward the right answer
- **model** — Pibbo performing the right answer itself

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`roundRules`** — pure functions in `@pibbo/domain/rounds` counting wrong answers per round and returning `hint` or `model`.
- **`RoundFeedback`** — route-scoped service bound to `ROUND_FEEDBACK`; plays praise without awaiting it and dismisses it through the injected `CLOCK` after at most 1.5 s.
- **`PraiseComponent`** — presentation component (`pb-praise`) that does not capture pointer events.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-026` | `L1-023` | Retry and praise |

Acceptance criteria of `L2-026` (Retry and praise):

1. Given any wrong answer, when it is made, then nothing earned is removed, no harsh sound plays, and a hint is given before the child tries again; in the check game the question is not tried again and the check moves on instead (`L2-023` #2, ADR 0039).
2. Given three wrong answers in one round, when the third occurs, then Pibbo models the correct answer and the round completes (not in the check game, which moves on after one).
3. Given a correct answer, when praise plays, then it lasts no more than 1.5 s and a touch on the next control is accepted during it.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for retry and praise](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Content arrives from `Pibbo.Api` through the service worker cache; nothing a child does is sent back.

![C4 container view for retry and praise](diagrams/c4-container.png)

### Components

Activity pages report each answer to `roundRules` and act on the returned outcome through `RoundFeedback`.

![C4 component view for retry and praise](diagrams/c4-component.png)

### Class structure

`RoundAttempts` is the only state; the rest is behaviour.

![Class diagram for retry and praise](diagrams/class.png)

### Three wrong answers, then a right one

The first two wrong answers give hints; the third models the answer and completes the round. Praise does not block the next touch.

![Sequence for three wrong answers, then a right one](diagrams/sequence-wrong-wrong-wrong.png)

## Decisions (journey 3)

- `answerOutcome(wrongSoFar, right)` in `@pibbo/domain/rounds` returns `right`, `hint`, or `model` on the third wrong answer (`MAX_WRONG_ANSWERS = 3`).
- Praise is Pibbo's cheer and the praise recording; the page ends the cheer through `CLOCK.after(1500)` (ADR 0007) and Next is live throughout. The answer bar's message ("Yes! 7 toys.") stays until the next round.
- A wrong answer plays no harsh sound: the hint is shown and spoken.

## Decisions (issue #282)

- In Count the toys the hint is a fresh count (ADR 0038): Pibbo says "Hmm, let’s count them again.", shown in the answer bar, and the stamps clear so the child counts each toy again before choosing again. The stamps are a count in progress, not something earned, so `L2-026` #1 holds: the round, its progress step and every star stay, and no harsh sound plays. The third wrong answer is still modelled with the toys counted (`L2-026` #2).
- The check game's how-many hint stays "Let’s count them together." (ADR 0027). Superseded by issue #281: the check game has no hints now.

## Decisions (issue #281)

- The check game does not use `answerOutcome` (ADR 0039): its `checkQuestionRound` gives `right` or `wrong` on the first answer, and either is over. A wrong answer removes nothing and plays no harsh sound (as `L2-026` #1 asks), but instead of a hint before another try it is praised for effort, "Good try! On to the next one.", shown in the lilac answer bar and spoken, and Next goes on to the next question. Nothing is modelled, so `L2-026` #2 does not apply there.
- Praise for a right answer in the check game is unchanged (`L2-026` #3).
