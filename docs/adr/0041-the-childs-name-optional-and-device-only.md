# 0041: A grown-up may set the child's name, kept on the device and never said

**Status:** Accepted (issue #277, decided by the repository owner); supersedes the no-name parts
of ADR 0006 #1, ADR 0013 (Add together's players), ADR 0028 #1 and the design
`content-service/hold-nothing-about-a-child`, and amends ADR 0029 (what Clear progress erases); #3's spoken turn amended by ADR 0042

## Context

The prototype carries a child's name, "Maya", to Home (a child badge with the initial in a leaf
circle, and the lesson card's greeting "Hi Maya! Today's lesson"), to Add together ("Maya adds
3", with an editable partner "Dad adds 4") and to the check game's results ("Look what you can
do, Maya!"). `docs/ui-inventory.md` lists all of them as missing. Earlier decisions removed the
name for privacy: ADR 0006 drew Home with "nothing about the child (no name, no stars)", ADR
0013 and `L2-008` #1 made Add together's players a star and a moon, ADR 0028 #1 keeps "no name,
age, answer, miss, time or count", and audit #34 recorded the name as a departure.

In issue #277 the repository owner decided that the privacy concern does not apply, because all
data in Pibbo is fake sample data and there is no real child data, and asked for the name back:
set by a grown-up behind the gate (ADR 0028), kept on the device only, optional, and with no name
set every screen reading exactly as it does today. The child never types.

Pibbo never synthesises speech (`AGENTS.md`), so there can be no recording of a name a grown-up
types, while `AGENTS.md` asks that whatever Pibbo shows is also said.

## Decision

1. **One optional name, set by a grown-up, kept on the device only.** The grown-up area gains a
   "Child's name" section between Volume and Progress: a text field, Save name and, once a name
   is kept, Clear name. It is a step of the grown-up screen, behind the gate, like Clear
   progress (ADR 0029), not a dialog. The name is kept in `localStorage` under `pibbo:name`
   through a contract of its own, `ChildNameStore` (`read`, `save`, `clear`) with the token
   `CHILD_NAME_STORE` in `@pibbo/api`. `BrowserChildNameStore` implements it, and each screen
   that shows the name (Home, Add together, the check game, the grown-up area) binds it in its
   own `providers`, so none of it is in the initial bundle (`app.config.ts` binds every token
   but those a lazy route binds). Nothing is sent anywhere. Clear name, saving an empty field
   and Clear progress (which removes every `pibbo:` key but the volume) each remove it.
2. **Checked before it is kept and before it is used.** `childName(value)` in
   `@pibbo/domain/storage` is a pure function: it trims, collapses spaces, and accepts only
   letters (any script, with their marks), spaces, hyphens and apostrophes, at most 20
   characters; anything else is `null`. The grown-up area saves only what it accepts and says
   why otherwise; `BrowserChildNameStore.read` passes the stored value through it, so a missing or damaged value
   counts as no name. The name is always rendered as text (Angular interpolation), never markup.
3. **Shown, never said.** The name is the one thing Pibbo shows and does not say. A line that
   carries it is said by its recording without the name: the results title shows "Look what
   you can do, Maya!" and says "Look what you can do!". The child pill on Home is a label like
   the wordmark: not a button, it says nothing when touched. The star's controls carry the name
   only for a screen reader ("Maya adds one"); the spoken line stays "Star and Moon, add ducks
   to the pond." (`L2-008`; it was "Star's turn" until ADR 0042).
4. **Where it shows.** With a name: the child pill (`.pill--child`, `pb-child-pill`) under
   Home's top bar; after the star in Add together's star panel ("Maya adds 3"); and at the end
   of the check game's results title. Nowhere else, and not in any stored progress.
5. **What is not built.** The partner's editable name ("Dad adds 4") is not built: editing it in
   the game would ask a child to type, and the moon stays the grown-up or friend playing along.
   The lesson card greeting "Hi Maya! Today's lesson" waits for the lesson card (issue #279):
   Home today has the Lesson picture in the top bar (ADR 0026). When it comes, its recording
   says the line without the name, as in #3.
6. **Fits at every width.** A long name wraps in the pill and the results title; in Add
   together's panel it ends in an ellipsis (on a phone on its side "adds 3" is left to the sum
   and a screen reader), so a round never scrolls.

## Consequences

ADR 0006's "no name", ADR 0028 #1's "no name" and `content-service/hold-nothing-about-a-child`
no longer hold for this one optional value; nothing else about a child is kept, and the backend
still holds nothing about any child. `L1-025` names the exception and `L2-041` the behaviour;
`L2-008` #1, `L2-023` #1, `L2-029` #4 and `L2-037` #4 and #5 point to it. The initial bundle
does not grow: the check and the pill load with the lazy Home, Add together, check game and
grown-up routes. A browser that clears its storage forgets the name, as it forgets progress.
