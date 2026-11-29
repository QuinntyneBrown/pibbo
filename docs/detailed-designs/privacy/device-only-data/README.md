# Nothing about a child leaves the device

## Overview

Pibbo collects nothing about a child but the one optional name a grown-up may set behind the gate, which stays on the device (`L2-041`, ADR 0041). The browser makes only GET requests to Pibbo's own origin, and none carries progress or answers. Pibbo asks for no microphone, camera, location or notification permission. Anything kept, the name included, stays in on-device storage and is erased by clear progress.

## Description

The feature is a vertical slice through the Angular workspace: the page in the `pibbo` application, presentation components in `@pibbo/components`, pure rules in `@pibbo/domain`, and the contracts and tokens in `@pibbo/api`.

- **`ProgressStore`** — contract in `@pibbo/api` (`PROGRESS_STORE`) with `BrowserProgressStore` over `localStorage` under a `pibbo:` key prefix (ADR 0026). `read` takes a guard and treats missing, old or damaged data as absent; `clearProgress` removes every Pibbo key but the volume, and every IndexedDB database named `pibbo…`.
- **The child's name** — `pibbo:name`, a string, behind the contract `ChildNameStore` (`CHILD_NAME_STORE` in `@pibbo/api`: `read`, `save`, `clear`), implemented by `BrowserChildNameStore` and bound by each screen that uses it (Home, Add together, the check game, the grown-up area), never in `app.config.ts`, so the initial bundle does not grow. It is written only by the grown-up area and only once `childName` (`@pibbo/domain/storage`) accepts it: letters, spaces, hyphens and apostrophes, at most 20, trimmed and with single spaces. `read` passes the stored value through `childName` again, so a missing, damaged or edited value counts as no name, and renders it as text. It is never in a request: the privacy spec plays with a name set and checks no request carries it. Clear name, saving an empty field and clear progress remove it.
- **Stars** — `pibbo:stars` (`L2-042`, ADR 0043): for each game finished, a count from 1 to 3, and the lessons done; nothing else, no date, answer or miss. Read and written through `PROGRESS_STORE` with the pure rules in `@pibbo/domain/storage/stars.ts`; a damaged or unknown value counts as no stars; only ever added to in play, erased with everything else by clear progress, and never in a request.
- **`Content Security Policy`** — `connect-src 'self'` and `default-src 'self'` stop calls to any other origin.
- **`Network-guard fixture`** — Playwright fixture that fails a spec on any request off the Pibbo origin, any request left unanswered and any ask for the microphone or the camera.
- **`privacy.spec.ts`** — opens every activity Home lists and plays it a little, then the check game and the grown-up area: only GET requests to the Pibbo origin, with no query and no body; no permission asked for; nothing on any screen leads to another origin (ADR 0030).

## Requirements

The feature realises the following level-2 (L2) requirements. Each L2 requirement refines a level-1 (L1) requirement, cited by identifier.

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-029` | `L1-025` | Nothing about a child leaves the device |
| `L2-041` | `L1-025`, `L1-030` | The child's name: optional, set by a grown-up, kept on the device, shown and never said (ADR 0041) |
| `L2-042` | `L1-021`, `L1-022`, `L1-025` | Stars for effort: a game earns a star each time it is finished, up to three, a lesson one when done; shown on Home, the lesson and the check results, kept on the device, never taken away (ADR 0043) |

Acceptance criteria of `L2-029` (Nothing about a child leaves the device):

1. Given a full Playwright run of every activity, when network traffic is captured, then only GET requests to the Pibbo origin are made and none carries progress or answers.
2. Given the app, when audited, then it requests no microphone, camera, location or notification permission.
3. Given the built app, when scanned, then it has no third-party analytics, advert, social or tracking script, and no link to another origin.
4. Given the grown-up area, when "clear progress" is confirmed, then all Pibbo progress and the child's name in localStorage and IndexedDB are erased.

Acceptance criteria of `L2-041` (The child's name):

1. Given the grown-up area, when it is shown, then a "Child's name" section between Volume and Progress offers a text field labelled "Name", Save name and, once a name is kept, Clear name. A child never types: the field is only behind the gate.
2. Given a name typed in the field, when Save name is touched (or Enter pressed), then a name of letters, spaces, hyphens and apostrophes, at most 20 once trimmed and with single spaces, is kept on the device only and "Name saved." is said in a status; anything else is not kept, what was kept stays, and the field is marked invalid with the rule in words and an icon. Saving an empty field clears the name.
3. Given a kept name, when Clear name is touched, then it is removed and "Name cleared." is said; clear progress removes it too.
4. Given a kept name, then Home shows the child pill, Add together's star panel "Maya adds 3", and the results title "Look what you can do, Maya!".
5. The name is shown only, never said: each line's recording says it without the name.
6. A missing, damaged or refused stored name counts as no name, and every screen reads as without it.
7. The name is rendered as text and fits at every width without scrolling.
8. The name is never sent anywhere.

## Diagrams

### System context

The child uses Pibbo directly; a grown-up is beside or nearby and is not needed to make the feature work. No third-party system takes part.

![C4 system context for nothing about a child leaves the device](diagrams/c4-context.png)

### Containers

The feature runs in the `pibbo` single-page application. Content arrives from `Pibbo.Api` through the service worker cache; nothing a child does is sent back.

![C4 container view for nothing about a child leaves the device](diagrams/c4-container.png)

### Components

Only `ProgressStore` touches storage; nothing in the app sends progress anywhere.

![C4 component view for nothing about a child leaves the device](diagrams/c4-component.png)

### Class structure

Every stored value is versioned and guarded on read.

![Class diagram for nothing about a child leaves the device](diagrams/class.png)

### Clear progress

Clear progress, confirmed in the grown-up area, removes every Pibbo key and database.

![Sequence for clear progress](diagrams/sequence-clear-progress.png)
