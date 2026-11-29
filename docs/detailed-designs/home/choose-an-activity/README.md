# Choose an activity from Home

## Overview

Home is the first screen of Pibbo. It lets a child who cannot read choose what to practise.
It shows two *groups* — Count and Read — as pictures, plus a picture for guided lessons and one for the check game.

- **group** — set of activities of one kind shown together, Count or Read
- **activity picture** — touch target that names an activity by picture and by a spoken recording

Touching a group picture speaks its name and shows that group's activities, at most 6 per screen. Touching an activity picture once speaks its name and opens it. Home is also the touch that unlocks sound in the browser.

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`HomePage`** — route component in `pibbo` at `/`, in the initial bundle. It reads the activity catalogue, tracks the chosen group in a signal and navigates to the lazy activity route.
- **`GroupSwitch`** — presentation component (`pb-group-switch`, block `.switch--groups`): the Count and Read group pictures, the chosen one marked with `aria-pressed` and a tick.
- **`ActivityGridComponent`** — presentation component (`pb-activity-grid`, block `.game-group`) laying out at most 6 `pb-activity-picture` targets, each at least 60 × 60 px with at least 16 px between targets.
- **`ActivityPictureComponent`** — presentation component (`pb-activity-picture`, block `.game-card`): picture, accessible name and `touched` output, through `pbTap`.
- **`ActivityPlaceholder`** — lazy route component in `pibbo` standing in for an activity not built yet: its name and one large way back to Home (ADR 0006).
- **`ActivityCatalogue`** — data in `@pibbo/domain` listing groups, activities, their pictures, recordings and route paths.
- **`AudioUnlock`** — part of the `AudioPlayer` implementation; the first touch on Home resumes the audio context.
- **`GrownUpEntry`** — small corner control leading to the grown-up gate (`grown-up/grown-up-gate`). Deferred to journey 24.
- **`ChildPill`** (`pb-child-pill`, `.pill--child`) — with a name a grown-up set (`L2-041`, ADR 0041), Home reads the name once from `CHILD_NAME_STORE` (bound by Home itself, checked with `childName`) and shows, under the top bar in `.home__me`, the name's initial (`nameInitial`, upper case, hidden from a screen reader) in a leaf circle and the name as text. It is a label, not a button: it says nothing and takes no touch. A long name wraps. With no name, or a damaged one, nothing is drawn and Home is as before. The lesson card greeting "Hi Maya!" waits for the lesson card (issue #279).
- **`Stars`** (`pb-stars`, `.stars`) — presentation of a game's three stars: inputs `count` (0 to 3) and `size` (`sm`, `md`, `lg`); `role="img"` named "2 of 3 stars", each star `aria-hidden`, lit ones `.star--on`. `ActivityGrid` takes a `stars` input (activity id to count) and `ActivityPicture` a `stars` input, drawn in `.game-card__stars` at the foot of the glyph band (no taller card), after the title in the DOM; More has none. Reused by the check results and, in issue #279, the lesson card.
- **`StarPill`** (`pb-star-pill`, `.pill--stars`) — the total of every star, a lit star then the number, `role="img"` named "13 stars"; a label like the child pill. Home draws it first in `.home__me` while the total is above 0.
- **Stars** (`@pibbo/domain/storage/stars.ts`, `L2-042`, ADR 0043) — pure rules over `pibbo:stars` (`{ version: 1, games: { <id>: 1..3 }, lessons: [<id>] }`): `readStars(value, games, lessons)` returns each known game's stars (0 to 3) and the lessons done, anything missing, damaged, unknown or out of range counting as none; `earnGameStar(value, id, games, lessons)` and `earnLessonStar(value, id, games, lessons)` return what to keep, only ever adding (a game stops at 3, a lesson counts once); `starTotal` adds them up. Read and written through `PROGRESS_STORE`, so no new token is bound. Home reads them once on opening.
- **Finishing a game** — `RouterActivityExit.finish` returns a game opened from Home to `/?group=<group>&finished=<its path>`. Home's `finished` input names the activity by its path; Home earns its star with `earnGameStar`, writes it, and replaces the address without `finished`, so a reload never earns it twice; then the stars and the total show the new count.

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-024` | `L1-022` | Home screen. Home shows two groups, Count and Read, each a picture spoken when touched. Choosing a group shows its activities as pictures, at most 6 per screen. |
| `L2-041` | `L1-025`, `L1-030` | The child's name: optional, set by a grown-up, kept on the device, shown and never said (ADR 0041) |
| `L2-042` | `L1-021`, `L1-022`, `L1-025` | Stars for effort: a game earns a star each time it is finished, up to three, a lesson one when done; shown on Home, the lesson and the check results, kept on the device, never taken away (ADR 0043) |

Acceptance criteria of `L2-024` (Home screen):

1. Given Home, when the child touches the Count picture, then "Count" is spoken and the counting activities are shown.
2. Given any activity picture, when touched once, then its name is spoken and it opens.
3. Given Home on any viewport, when shown, then nothing scrolls and every target is at least 60 x 60 px with at least 16 px between targets.
4. Given Home, when shown, then guided lessons and the check game each have their own picture.
7. Given a group with more than 6 activities, when it is chosen, then 5 are shown with More; touching More speaks "More" and shows the next screen, and the last screen's More shows the first again (ADR 0014; `activityScreen` in `@pibbo/domain`, `ActivityGrid` emits `more`).

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for choose an activity from home](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Content arrives from `Pibbo.Api` through the service worker cache; nothing a child does is sent back.

![C4 container view for choose an activity from home](diagrams/c4-container.png)

### Components

`HomePage` reads `ActivityCatalogue`, renders it through `ActivityGridComponent`, and navigates to the chosen activity's lazy route.

![C4 component view for choose an activity from home](diagrams/c4-component.png)

### Class structure

The catalogue is plain data; `HomePage` holds only the chosen group.

![Class diagram for choose an activity from home](diagrams/class.png)

### Choose a group and an activity

The first touch unlocks sound. The group name is spoken and shown, then one touch on an activity speaks its name and opens it (`L2-024`).

![Sequence for choose a group and an activity](diagrams/sequence-choose-group-and-activity.png)

## Decisions (journey 2)

- Home shows only activities that exist in `ACTIVITY_CATALOGUE`: Count the toys and Sound it out, each behind a lazy placeholder route until journeys 3 and 4 (ADR 0006).
- `HomePage` is the lazy route at `/`. The chosen group is a signal, also kept in the URL as `?group=count|read` so the placeholder's Home button returns to the group; nothing is stored.
- Once an activity picture is touched, Home ignores every further touch until it has navigated (`L2-035` #3).
- `L2-024` #4 (lesson and check game pictures) is deferred to journeys 22 and 23. Content comes from the bundle; there is no `Pibbo.Api` (journey 27).

## Decisions (issue #278)

- Stars come back for effort only (ADR 0043, reversing audit #33 and #43): three a game card, lit by finishing the game, and a total pill; nothing takes one away. The pill and the stars are labels for a screen reader and take no touch, as the child pill does.
- The star is earned where the child lands after a finish (Home or the lesson path, both lazy), from the `finished` parameter, so the rules are not in the initial bundle; only the parameter is added to `RouterActivityExit`.
- The class diagram's `.puml` changed; its PNG needs re-rendering (no PlantUML renderer was available).

## Open questions

- The recordings for "Count", "Read" and each activity name are placeholder silences; a person must record them.
- The tap thresholds (48 px palm, 12 px movement, 700 ms long press) need tuning on real devices.
