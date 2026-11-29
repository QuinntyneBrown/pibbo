# 0037: Rocket countdown starts from 3 to 20, and stacks below 768 px

**Status:** Accepted (issue #283); amends ADR 0011 #3 and reverses audit resolutions #111 and #112

## Context

ADR 0011 #3 drew a Rocket countdown start from 5 to 20, as `L2-006` said, and audit resolution
#111 (`docs/mocks/audit-resolutions.md`) recorded the prototype's starts of 3 and 4 as outside
it. To fit a start of 20 and the answer bar on a phone with no scrolling, the mocks also kept the
launch beside the numbers at every width, and audit resolution #112 recorded that the prototype
stacked it below 768 px. `docs/ui-inventory.md` lists the prototype's Rocket countdown as
counting down from 3 to 20, with the track and the choices above the rocket on a narrow screen.
`AGENTS.md` leaves which numbers an activity covers undecided and never decided in code; the
repository owner has now decided, through the inventory and issue #283, that a countdown starts
from 3 to 20 and that the narrow layout stacks.

## Decision

1. **The owner's decision, recorded here.** A start is drawn from 3 to 20
   (`ROCKET_COUNTDOWN.smallest` is 3, data, not a rule). Nothing else about coverage or order is
   decided. Audit resolution #111 is reversed. Every number from 0 to 20 is already recorded.
2. **The check game follows.** Its countdown question (ADR 0027) draws from the same range, so
   from 3 it shows 3, 2, 1 and asks for 0; its choices are then 0, 1 and 2, since the three in a row
   it offers for every other answer would leave out 0.
3. **Below 768 px, upright, the launch stacks** below the track and the choices, as the
   prototype draws it, and takes the height left over (at least 7rem, at most 20rem), so a start
   of 20 and the answer bar fit a 320 × 568 and a 360 × 640 phone with nothing to scroll. The
   rocket and each notch remain shares of the launch's height (ADR 0011 #5), so a shorter launch
   still shows the whole climb. Audit resolution #112 is reversed for a phone held upright.
4. **On a phone on its side the launch stays beside the numbers** (no taller than 480 px):
   stacked, the track, the choices and the launch would not fit 360 px of height, and nothing
   may scroll during an activity (`AGENTS.md`, One thing at a time). From 768 px the launch
   stands beside the numbers, as before.

## Consequences

A start of 3 is the shortest round: three right choices blast off. The round's rules are
unchanged; a spec reaches a start of 10 with the `seed` fixture option 18, and a start of 3 with
7, now that the range holds eighteen starts.
