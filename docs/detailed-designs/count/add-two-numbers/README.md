# Add two numbers together (pass and play)

## Overview

Two players share one device. At the same time, each with their own + and −, they add a set of 1 to 5 things by touching (ADR 0042); once each set has a thing, Done asks how many there are altogether (2 to 10). Each player is shown by a symbol and colour — a star, a moon — never by a name. With a name a grown-up set (`L2-041`, ADR 0041), the star's panel also shows it, "Maya adds 3"; it is never said. No avatars, scores, winners or losers exist.

- **turn symbol** — star or moon naming a player (`.turn`), shown by shape as well as colour; since ADR 0042 it no longer marks a turn

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`AddTogether`** — route component in `pibbo` (selector `pb-add-together`, route `/count/add`), loaded by `loadComponent` when the child chooses the activity. It holds the round in a signal, asks the rules for each touch, plays recordings through `AUDIO_PLAYER` and hands state to the presentation component.
- **`TurnSets`** — presentation component in `@pibbo/components` (selector `pb-turn-sets`): the two players with their turn symbol and their ducks, the sum with each player's own + and − on its side (`.turn-controls--star` under the star, `.turn-controls--moon` under the moon, each tinted as its player) while they add or, once Done is touched, the three numeral choices in their place. It takes the round's sets, whether the players are adding (`adding`), the choices, the numeral picked, whether it is locked and the star's name (`starName`, or none) as signal inputs, emits `added`, `took` and `picked`, and injects no service.
- **`AddRound`** — immutable round state in `@pibbo/domain/counting` (`adding`, `choosing`, `retry`, `done`) with the two sets; there is no turn (ADR 0042). Every transition returns a new value.
- **Addition rules** — pure functions in `@pibbo/domain/counting` with unit tests: `startAddRound`, `addThing` and `takeThing` (for either player while adding, changing only that player's set, 0 to 5), `finishAdding` (Done: a thing in each set, then the choices from the injected `RandomSource`), `pickTotal`, `checkTotal` and `chooseAgain`.
- **`AudioPlayer`** — contract in `@pibbo/api` bound to `AUDIO_PLAYER`. Playing a recording stops the one before it; a recording that cannot play resolves as `unavailable`, and what it says is already shown.
- **Retry and praise** — a wrong total counts every duck aloud from 1 and shows "Count all the ducks together, one by one." with Try again; a right one says and shows "3 and 4 make 7! Great teamwork.", brief praise that never blocks Next (ADR 0013).
- **The star's name** — `AddTogether` reads the name once from `CHILD_NAME_STORE` (bound by the activity, checked with `childName`) and passes it as `starName`. With it, the star's panel shows `.player__who` after the star (`.player__name--named`) and the star's + and − are named "Maya adds one" and "Maya takes one away"; what is said stays "Star and Moon, add ducks to the pond." A long name ends in an ellipsis; on a phone on its side "adds 3" is left to the sum and a screen reader. The moon has no name: an editable partner name would ask a child to type.
- **Both at once** — `AddTogether` handles each touch alone, in the order it arrives: a touch on a pair asks `addThing` or `takeThing` for that pair's player only, sets the round and plays that set's new number (a new recording stops the last), so a stray touch on the other pair changes only the other set, by one, and − puts it back. The sum shows both numbers as they change and is a polite live region. Done is ready once each set has a thing; after it neither pair is drawn (ADR 0042).
- **Layout** — on a phone held upright the sum takes its own line and the two pairs share the line under it, one at each side (four 64 px buttons and their 16 px gaps fit 320 px); on a phone on its side and from 640 px they stand in one row with the sum, so 5 + 5 fits 320 × 568 and 568 × 320 with nothing to scroll.
- **Nothing recorded** — the round holds two counts in memory and is discarded when the round ends; no avatar, score, winner or loser exists, and the round keeps no name.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-008` | `L1-006` | Add two numbers together (pass and play). Two players share one device and add at the same time: each has their own + (and − to take one away) and builds a set of 1-5 things; there is no turn order. Once each set has at least one thing, Done asks for the total (2-10); the players choose a numeral and touch Check. No avatars or scores are recorded (ADR 0042). |
| `L2-041` | `L1-025`, `L1-030` | The child's name: optional, set by a grown-up, kept on the device, shown and never said (ADR 0041) |

Acceptance criteria of `L2-008` (Add two numbers together (pass and play)):

1. Given a new round, when it starts, then both players are shown by a symbol and colour (a star, a moon), never by a name, each with their own + and −, "Star and Moon, add ducks to the pond." is spoken and shown, and Done waits until each set has at least one thing. A child's name a grown-up set is shown after the star, never said (L2-041 #4).
2. Given player 1 added 3 and player 2 added 4, when both sets are shown, then "how many altogether?" is spoken and 7 is among 3-5 numeral choices.
3. Given the total is 7, when 6 is chosen and checked, then all things are counted aloud from 1 to 7, "Count all the ducks together, one by one." is shown, and after Try again the players choose again.
4. Given the round ends, when it completes, then no winner, loser or score is shown.
5. Given the star has added 3, when the moon's + or − is touched (a stray touch on the other panel), then only the moon's set changes, by one, and its new number is spoken; the star's set, the sum's other number and the step stay as they are, and nothing counts twice.
6. Given either player touches + or −, when the set changes, then the sum shows the new numbers at once ("3 + 4 = ?") and a screen reader hears the change; + is not offered at 5 things and − not at 0.
7. Given Done has been touched, when the players choose the total, then no + or − is shown and neither set changes until the next round.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for add two numbers together (pass and play)](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Content arrives from `Pibbo.Api` through the service worker cache; nothing a child does is sent back.

![C4 container view for add two numbers together (pass and play)](diagrams/c4-container.png)

### Components

`AddTogether` composes `TurnSets` for presentation and calls the addition rules for every decision. The page is the only part that injects tokens; the rules hold no Angular dependency.

![C4 component view for add two numbers together (pass and play)](diagrams/c4-component.png)

### Class structure

`AddRound` is the value the rules transform; `AddTogether` holds it in a signal and passes it to `TurnSets`. The diagrams predate ADR 0013 and still draw the earlier names; the class and sequence sources (`.puml`) follow ADR 0042 and their PNGs need re-rendering.

![Class diagram for add two numbers together (pass and play)](diagrams/class.png)

### Add at once and find the total

Both players add things at once, each with their own + and −, and Done ends the adding; the total question offers three numerals; a wrong total counts all things aloud from 1.

![Sequence for add at once and find the total](diagrams/sequence-pass-and-play.png)
