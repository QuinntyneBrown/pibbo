# 0042: Add together: both players add at once, each with their own + and −

**Status:** Accepted (issue #285, decided by the repository owner); supersedes ADR 0013 #1 (the
ring on the player whose turn it is) and #2 (turns in order, + and − only for that player), and
the spoken turn in ADR 0041 #3; reverses audit resolutions #124 and #126 (and #122 and #129 with
them)

## Context

The prototype drew + and − on both player panels at once and let both players add at the same
time. ADR 0013 #2 gave them only to the player whose turn it was, drawn beside the sum
(`.turn-controls`), with Done passing the turn from the star to the moon; the mock audit
recorded that as a departure (audit #124: only the player whose turn it is has + and −; #126:
the one pair beside the sum; #122: turns in order; #129: the ring that marks the turn).
`docs/ui-inventory.md` lists "Minus button per player" and "Plus button per player" as missing.
In issue #285 the repository owner asked for both players' controls together, with a stray touch
on the other panel breaking nothing.

Live controls for both players and a turn order do not mix: with the moon's + live during the
star's turn, either the touch does nothing (a dead button a child cannot read as "wait") or it
changes the moon's set, and then the turn means nothing. So the turn order goes with it.

## Decision

1. **Both players add at once, in no order.** A round starts with both sets empty and both
   players' + and − live. Pibbo says and shows "Star and Moon, add ducks to the pond." No
   player is marked as having the turn: the ring (`.player[aria-current="step"]`) is gone; the
   star and the moon still tell the players apart by shape and colour, never by a name (the
   star may carry the name a grown-up set, ADR 0041). `L1-006` says "playing with another person"
   where it said "taking turns".
2. **Each touch changes only its own set.** A pair is a player's own: + adds one thing to that
   player's set and says the set's new number (one touch, one number), − takes one away and
   says the number left (silence at 0). A touch on the other player's pair, a stray one
   included, changes only that other set, by one, and − puts it back; it never changes the
   first set, ends the adding or counts twice. A set holds 0 to 5; + is not offered at 5 and −
   not at 0 (disabled, as before).
3. **Where the pairs stand.** One pair on each side of the sum (`.turn-controls--star`,
   `.turn-controls--moon`): under its player, tinted with its player's soft colour, named for it
   ("Star adds one", "Moon takes one away"; the name a grown-up set for the star). On a phone
   held upright the sum takes its own line and the pairs share the line under it, one at each
   side, so four 64 px buttons and their 16 px gaps fit 320 px and the round fits 320 × 568
   with nothing to scroll; on a phone on its side and from 640 px they stand in one row with
   the sum. Inside the panels they would not fit: a panel is 126 px wide on a 320 px phone.
4. **One Done.** Done (in the answer bar) is ready once each set has at least one thing, so a
   sum is 2 to 10 as before. It puts both pairs away and asks "How many altogether?"; the three
   choices take the pairs' place and neither set changes until the next round.
5. **The round in `@pibbo/domain/counting`.** `AddRound` loses `turn`; its phase `turn` becomes
   `adding`. `addThing` and `takeThing` take either player while adding; `passTurn` becomes
   `finishAdding`, which needs a thing in each set. The rest (`pickTotal`, `checkTotal`,
   `chooseTotalAgain`, the choices from the injected `RandomSource`) is unchanged.
6. **Recordings.** "Star’s turn. Add ducks to the pond." and "Moon’s turn. …" are replaced by
   one placeholder recording, "Star and Moon, add ducks to the pond."
   (`/recordings/count/star-and-moon-add-ducks.wav`).

## Consequences

The mocks' `moon-turn` state becomes `adding` (both sets being built, Done ready) and `named`
now draws the adding step with the name on the star's pair. `L2-008` #1 is rewritten and gains
#5 to #7 (a stray touch, the sum as either set changes, nothing changes after Done). The turn
symbols keep their `.turn` class name: they now name a player, not a turn. Two players can now
touch at once; each touch is still handled alone, in the order it arrives, so no count is lost
or doubled. Nothing is kept: the round still holds two counts in memory.
