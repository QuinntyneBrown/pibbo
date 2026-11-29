# 0046: The brand sheet is a grown-up screen behind the gate, with its tagline edited in place

**Status:** Accepted (issue #288, decided by the repository owner); amends ADR 0029 (the
grown-up screen gains a child route and the gate moves to its shell) and ADR 0041 #1 (what Clear
progress erases)

## Context

The prototype's "Pibbo Brand" frame (`docs/mocks/pages/brand/default.html`) is a brand sheet:
the primary lockup, three lockups, app icon tiles, Pibbo's four moods, the colour swatches and
the two typeface cards, with two review arguments, the hero's mood and the tagline.
`docs/ui-inventory.md` lists it with no page. It does not help a child count or sound out a
word, so `AGENTS.md` would not build it for a child; the repository owner asked for it in issue
#288 as a grown-up screen behind the gate, never linked from Home, with the tagline edit for the
grown-up only, in a CDK Dialog, kept on the device and checked before use.

The grown-up screen (ADR 0029) was one lazy component, `/grown-up`, whose first step was the
gate. ADR 0029 #4 also found that a CDK Dialog brings parts of Angular's core into the initial
bundle. The initial total is 244.37 kB of a 245 kB budget.

## Decision

1. **A lazy child route of the grown-up screen.** `/grown-up` loads `grown-up.routes.ts`: a shell
   (`GrownUpShell`) whose first step is the gate and which then shows a router outlet, with the
   area at `''` and the brand sheet (`BrandSheet`) at `brand`, each a `loadComponent`. The shell
   keeps Home's address from the entry's navigation state; the area's Back to Pibbo returns
   there. Passing the gate once lets a grown-up move between the area and the sheet; typing or
   reloading either address builds a new shell, so the gate comes first (L2-037 #7). The area's
   code now loads only after the gate is passed.
2. **Reached only from the area.** About Pibbo gains "See the brand sheet", a button (the area
   keeps no link, L2-037 #4). The sheet's top bar has Back to grown-ups. Home is unchanged.
3. **The mock's sections, from the shared components.** The sheet draws the mock's sections with
   `pb-pibbo` and `pb-wordmark`. `PibboMood` gains `think` (the eyes look up, as the mock draws
   Hmm) and `pb-wordmark` gains `tone` (`ink`, `white`). The sheet reads the brand guide's own
   paper, muted text, line and sky in the light theme, as the mock does: those tokens are a
   foundations partial (`styles/_brand-tokens.scss`) included only by the sheet's stylesheet, so
   they stay out of the initial `styles.css`.
4. **The hero's mood is chosen from the mood list.** The four mood cards are toggle buttons
   (`pb-mood-cards`, `.moods__card`, `aria-pressed`, a ring and a tick); the chosen face goes to
   the hero, named "Pibbo, Hmm" and so on. It is view state: not said, not kept.
5. **The tagline is edited in place, not in a CDK Dialog.** A first build opened a CDK Dialog from
   the lazy grown-up chunk: the initial total went from 244.37 kB to 259.46 kB (Angular core's
   `_debug_node` chunk +14.3 kB and rxjs schedulers), past the 245 kB budget, the same cost ADR
   0029 #4 measured. `AGENTS.md` allows a screen instead of a CDK Dialog and puts the initial
   bundle second only to privacy, so the issue's dialog is not built: Edit tagline opens the
   field (`pb-tagline-field`, `.tagline-field`) in its place on the same screen, with focus, Save
   tagline and Cancel (or Escape), like the child's name (ADR 0041) and Clear progress (ADR 0029).
   `@angular/cdk` stays out of the dependencies.
6. **Kept on the device and checked before use.** `TaglineStore` (`read`, `save`, `clear`) with
   `TAGLINE_STORE` in `@pibbo/api`, implemented by `BrowserTaglineStore` under `pibbo:tagline`
   and bound by the sheet's own `providers`. `tagline(value)` in `@pibbo/domain/storage` trims,
   collapses spaces and accepts letters, marks, numbers, punctuation and spaces only, at most 60
   characters; anything else is `null`. The sheet keeps only what it accepts; the store reads
   through the same check, so a damaged value shows the usual line (`USUAL_TAGLINE`). It is
   rendered as text. Saving an empty field clears it; Clear progress removes it with every other
   `pibbo:` key, and its confirmation now says so.

## Consequences

The brand sheet is the first grown-up screen that is not a setting; it is fake sample content
and holds nothing about a child. The gate moved from the area component to the shell, so the
area's markup and its specs stay as they were. A CDK Dialog stays allowed by `AGENTS.md` once its
cost to the initial bundle is paid for elsewhere; until then grown-up edits are steps of a screen.
