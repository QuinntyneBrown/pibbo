# Brand sheet

## Overview

Pibbo's brand sheet (the logo, lockups, app icons, Pibbo's four moods, the colour roles and the two typefaces) is a grown-up screen behind the gate, opened from the grown-up area's About Pibbo and never from Home. A grown-up can show another face in the hero lockup and change the tagline under the wordmark, kept on the device only (`L2-044`, ADR 0046).

- **brand sheet** — `/grown-up/brand`, a lazy child route of the grown-up screen; nothing on it is spoken
- **tagline** — the line under the wordmark: "Little steps in reading and counting." unless a grown-up kept another

## Description

The feature is a vertical slice through the Angular workspace: pages in the `pibbo` application, presentation components in `@pibbo/components`, a pure rule in `@pibbo/domain` and a contract and token in `@pibbo/api`.

- **`GrownUpShell`** — the lazy `/grown-up` route's component (`grown-up.routes.ts`). Its first step is the gate (`pb-gate`, as in `grown-up-gate`); then a router outlet with the area (`''`) and the sheet (`brand`), each a `loadComponent`. It keeps Home's address from the entry's navigation state and offers `leave()`, which the area's Back to Pibbo calls. Moving between the area and the sheet keeps the shell, so the gate is passed once; typed or reloaded, a new shell starts at the gate.
- **`GrownUpArea`** — as in `grown-up-gate`, with "See the brand sheet" (a button) at the end of About Pibbo, navigating to `/grown-up/brand`; the confirmation's text names the tagline.
- **`BrandSheet`** (`pb-brand-sheet`) — the sheet, block `.brand` as the mock: Back to grown-ups; the hero lockup (`pb-pibbo` at 168 px in the chosen mood beside `pb-wordmark` `hero` in the `h1`, and the tagline as text); Edit tagline or the tagline field, with a status; the lockups, icon tiles, mood cards, swatches and type cards. It binds `TAGLINE_STORE` in its own `providers` and reads the brand guide's paper, muted, line and sky from `styles/_brand-tokens.scss` in the light theme.
- **`MoodCards`** (`pb-mood-cards`, `.moods`) — four toggle buttons (`aria-pressed`) in a group labelled by the section heading, each a face, a name and its use; the chosen one has a ring and a tick. Outputs the chosen mood.
- **`TaglineField`** (`pb-tagline-field`, `.tagline-field`) — a form with the field labelled "Tagline" (at most 60), its rule as its description, Save tagline (submit, also Enter) and Cancel (also Escape); it focuses its input when shown and holds no rule of its own.
- **`Pibbo`** (`pb-pibbo`) — gains the mood `think`: the eyes look up.
- **`Wordmark`** (`pb-wordmark`) — gains `tone`: `ink` or `white`.
- **`tagline`** — `tagline(value: unknown): string | null` in `@pibbo/domain/storage`: trimmed, single spaces, letters, marks, numbers, punctuation and spaces only, at most 60; anything else `null`. `USUAL_TAGLINE` and `TAGLINE_KEY` sit beside it.
- **`TaglineStore`** (`TAGLINE_STORE`, `@pibbo/api`) — `read`, `save`, `clear`; `BrowserTaglineStore` keeps it under `pibbo:tagline` and reads through `tagline`, so a missing, damaged or edited value is none. Clear progress removes it with every other `pibbo:` key.

The tagline field is a step of the screen, not a CDK Dialog: a dialog opened from the lazy chunk grew the initial bundle from 244.37 kB to 259.46 kB, past its 245 kB budget (ADR 0046, as ADR 0029 found).

## Requirements

| L2 ID | Refines (L1) | Requirement |
|-------|--------------|-------------|
| `L2-044` | `L1-028`, `L1-029`, `L1-030` | The brand sheet behind the gate |
| `L2-037` | `L1-030` | Grown-up gate (#4, #5 and #7 name the brand sheet) |

Acceptance criteria of `L2-044` are in `docs/specs/L2.md`; the acceptance tests are `frontend/e2e/specs/brand-sheet.spec.ts`.

## Diagrams

No PlantUML renderer was at hand: `diagrams/class.puml` and `diagrams/sequence-edit-tagline.puml` need rendering to PNG.

### Class structure

The shell owns the gate and the way back to Home; the sheet owns the hero's mood and the tagline.

![Class diagram for the brand sheet](diagrams/class.png)

### Edit the tagline

The tagline is checked before it is kept and again when it is read.

![Sequence for edit the tagline](diagrams/sequence-edit-tagline.png)
