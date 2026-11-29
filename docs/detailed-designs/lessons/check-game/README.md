# Play the check game

## Overview

The *check game* presents 5 to 8 mixed *check questions* from what the child has practised and ends with *earned pictures* of what they can do and one *next game* to try. It shows no score, percentage, red mark or count of misses (ADR 0027); with a name a grown-up set, the title ends with it, shown only (`L2-041`, ADR 0041).

- **check question** — one instruction, something shown, three choices and Check
- **practised** — an activity the child has opened from Home
- **earned picture** — an activity's picture, standing for a question answered right
- **next game** — the one activity the results suggest, opened by Try it

With nothing practised the questions come from the first lesson's activities. Each question takes one answer: a wrong one is praised for effort, “Good try! On to the next one.”, and the check moves on (ADR 0039).

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`CheckGame`** — lazy route `/check` that plays the questions and then shows the results. It provides the asset preloader, fetches this question's and the next question's pictures and recordings, and stops sound and timers when it is destroyed or hidden.
- **`CheckQuestionView`** (`pb-check-question`) — presentation of what is shown and the three choices (`.stage--question`, `.show`, `.pick`).
- **`EarnedPictures`** (`pb-earned-pictures`) — presentation of the results: earned pictures grouped as Reading and Counting, each a button; the next game's line under the title (`.results__next`, `.results__game`); Try it (`.results__try`, Chunky ink with an arrow, output `tryIt`) and Home (`.results__home`) (`.results`, `.skills`). Its `stars` input (activity id to count) draws each earned picture's three stars with `pb-stars` in `.skills__stars` (`L2-042` #5).
- **`CheckCard`** (`pb-check-card`) — the check game's picture on Home (`.check-card--home`).
- **`ProgressBar`** (`pb-progress-bar`) — the shell's progress bar, also for 6 to 8 rounds.
- **`planCheck`**, **`makeQuestion`** — pure functions in `@pibbo/domain/rounds`: which activities are asked, and one question for each, from the activities' own content and the injected random source.
- **`CheckRound`** — pure state machine: `choosing`, then `right` or `wrong`, each over (ADR 0039). `checkQuestionRound` checks the choice. Either way the choice stays pressed, every choice is locked and Next goes on; no answer is ticked. A right answer gives brief praise ("Yes!", `L2-026` #3); a wrong one says and shows "Good try! On to the next one." in the lilac answer bar (`model` kind) while Pibbo looks puzzled (`oh`).
- **`checkResults`** — given also the child's name (from `CHILD_NAME_STORE`, bound by `CheckGame`, or none), the title "Look what you can do!" becomes "Look what you can do, Maya!" (`withName`); the recording is the same, said without the name. It is what the child sees and hears at the end: the activities answered right (`earnedActivities`: once each, in Home's order), grouped as Reading then Counting, with the title and the recordings to say. It is given no score, count or miss.
- **`nextGame`** — pure rule (`L2-040`, ADR 0040), given the ids asked and the ids answered right: the first missed activity in Home's order ("Let's practise"), else the first activity not asked in Home's order ("You're ready for"), else none. `checkResults` puts it in `next` and its lead and the activity's name recording after the title in `spoken`. Home's order is a stand-in until a lesson order is decided.
- **Try it** — `CheckGame` stops the sound, adds the suggested id to `pibbo:practised` as Home does, and navigates to its path; the activity's own leave returns Home.
- **Practice and results** (`@pibbo/domain/storage`) — `readActivities` checks a stored value (version 1, known ids, no repeats); `addActivities` adds without duplicates.
- **`ProgressStore`** — contract `PROGRESS_STORE` in `@pibbo/api`; `BrowserProgressStore` keeps JSON in `localStorage` under `pibbo:`, never throws, and `clearAll` removes every `pibbo:` key. Home records `pibbo:practised` when an activity is opened; the check game writes `pibbo:earned` when its results are shown.
- **Stars** — `CheckGame` reads `pibbo:stars` once with `readStars` (`L2-042`, ADR 0043) and gives the counts to `EarnedPictures`. The check earns and removes no star; a game opened by Try it earns its star when finished, as from Home.
- **`CHECK_GAME`** — content in `check-game-content.json`: the number of rounds, the first lesson's activities (a stand-in until journey 22), each question's instruction, the praise and "Good try! On to the next one." (`goodTry`), the result lines and the next game's leads (`practise`, `ready`). The content check fails the build when a recording is missing.

### Questions

| Activity | Shown | Choices |
|---|---|---|
| Count the toys, Count and write | toys | numerals |
| Which is bigger? | — | three numbers |
| Rocket countdown, Skip-count, Counting dance | numbers in order | numerals |
| Add together | two sets | numerals |
| Sound it out | a word | pictures |
| Letter sounds | a sound as shown | letters |
| Big and small letters | a big letter | small letters |
| Spell by sound | a picture, and its word spoken | words |
| Words and pictures | a picture | words |
| Spot the word | — (the word is spoken) | common words |
| Rhyme time | — | pictures |
| Build a sentence | a sentence without its last word | words |

A question has no hint: it is answered once (ADR 0039).

On the narrowest phones the results header is shorter, and on a phone on its side each subject's heading sits beside its pictures, so eight earned pictures never scroll. In that orientation sequences stay on one line and 14 things are drawn small beside the choices.

Reading choices are silent, a numeral says its number and a picture its word. Spell by sound shows the picture and speaks its word, so the spelling is not given away; Spot the word shows the word in its instruction, as the activity does.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-023` | `L1-021` | Check game. A check game presents 5-8 mixed rounds from what the child has practised and ends with pictures of what they can do. |
| `L2-042` | `L1-021`, `L1-022`, `L1-025` | Stars for effort: a game earns a star each time it is finished, up to three, a lesson one when done; shown on Home, the lesson and the check results, kept on the device, never taken away (ADR 0043) |

Acceptance criteria of `L2-023` (Check game), in short:

1. Results show only earned pictures: no score, percentage, red mark, count of misses or name. They are spoken and shown; each says its name when touched; with none, "You played the check game!" is shown with no list.
2. A wrong answer says and shows "Good try! On to the next one." with Next, which goes on to the next question (or the results); it is not asked again, no answer is shown, it earns nothing and nothing is taken away. This is the check game's own rule in place of `L2-026` #1 and #2 (ADR 0039).
3. Saved results stay on the device only and are erased by "clear progress": only the ids of activities practised and earned.
4. With no practice history, or one that is damaged or unreadable, the questions come from the first lesson's activities.
5. With history, the questions come from the practised activities only, 5 to 8 of them, never the same activity twice in a row when there are two or more.
6. Each question is spoken and shown, offers three choices, and Check takes no touch until one is chosen.
7. Home's check game picture says "What do I know?" and opens the game.

| `L2-040` | `L1-021` | Next game from the check. The results suggest one next game, spoken and shown, and Try it opens it. |
| `L2-041` | `L1-025`, `L1-030` | The child's name: optional, set by a grown-up, kept on the device, shown and never said (ADR 0041) |
|---|---|---|

Acceptance criteria of `L2-040`, in short:

1. With something missed, the first missed activity in Home's order: "Let's practise" and its name.
2. With nothing missed, the first activity not asked in Home's order: "You're ready for" and its name; with none, only Home.
3. Spoken in the order shown: the title, the suggestion, then each earned picture; the rule is pure and takes no score.
4. Try it (Chunky ink, arrow, 60 px, 16 px from Home) opens the game at its route and counts it as practised; its leave returns Home.
5. Home's order is a stand-in until a lesson order is decided.

## Diagrams

The class and sequence diagrams' sources now pass the child's name to `checkResults` (`withName`, ADR 0041); their PNGs need re-rendering.

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for play the check game](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Its content and recordings are bundled and served from Pibbo's own origin; nothing a child does is sent anywhere.

![C4 container view for play the check game](diagrams/c4-container.png)

### Components

`CheckGame` asks the rules for a plan and its questions, draws them with the presentation components, and reads and writes progress through `ProgressStore`.

![C4 component view for play the check game](diagrams/c4-component.png)

### Class structure

Only activity ids are stored; misses are never stored.

![Class diagram for play the check game](diagrams/class.png)

### Run the check game

Selection falls back to the first lesson; results show earned pictures and are saved on the device only.

![Sequence for run the check game](diagrams/sequence-run-check-game.png)

## Decisions (issue #281)

- A wrong answer moves on (ADR 0039, amending ADR 0027 #1): `CheckPhase` is `choosing | right | wrong`, `tryCheckAgain` and the count of misses go, and `CheckQuestion` loses `hint` and `answerSpoken`. `pb-check-question` loses its `right` input and tick. The check game's hint lines, "Here is the answer." and their recordings go from the content; `goodTry` and `check/good-try.wav` come in.
- Next after a wrong answer is the same control and step as after a right one, so the results follow the last question whichever way it was answered.

## Decisions (issue #276)

- The results suggest a game, not a sound (ADR 0040): "vowel teams, like oa in boat" would decide an order of sounds, which `AGENTS.md` leaves open. `nextGame` uses Home's order as a stand-in.
- Issue #276 says a wrong answer stays as `retry.html` drew it with Try again; ADR 0039 (issue #281) replaced that with "Good try! On to the next one." and is kept.
- Try it counts as practised (amends ADR 0027 #6), so a game first played from the results can be asked about in the next check.
- The class and sequence diagrams' `.puml` sources changed; their PNGs need re-rendering (no PlantUML renderer was available).

## Decisions (issue #278)

- Each earned picture shows its game's three stars, read from the same store as Home (ADR 0043). They count finishes, never the check's answers, so the results still hold no score.

## Open questions

- Which game comes next once a lesson order exists (ADR 0040 #3).

- Whether Pibbo remembers what a child has practised is for the repository owner to confirm (ADR 0027 #5).
- The first lesson's activities are a stand-in until journey 22 (ADR 0027 #4).
- "Clear progress" has no screen until journey 24; `ProgressStore.clearAll` is ready for it.
