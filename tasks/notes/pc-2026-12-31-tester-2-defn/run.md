# Small sessions D, E, F and N. "tester-2", 2026-12-31, from 04:51 UTC

Dev build of 25ac61eee (it calls itself v0.24.534), test copy 2, slot 5, reports and sends off, speedrun.com key and site token empty. Every start through `round-looked.py`: nothing loaded before the slot list was looked at, ANONYMOUS each time (`slot-list.jpg`). Whole output: `output-*.txt`.

| Step | Result | What was seen |
|---|---|---|
| D. 58 `--alone` (1k 4k 5k 6k) | PASS | 30 of 30: each control and row of GENERAL, DEATHS, GAME, ITEM CAPS, PAINT, RUN LINES, REPLAY and Edit HUD changed by a click and went back; On death's list opened and DEFAULT picked in it (`on-death-list.jpg`) |
| E. 44 `4k` | PASS | one click on DELETE asks, two at once delete, SEND answers the row (`held-reports.jpg`). SEND's report was queued, the local site answered it with HTTP 503: no arrival seen |
| E. 16 `2k` | NOT READ, twice alike | Name, Group and SAVE HERE worked, then the script stopped. Its own fault: SAVE HERE closes the menu by design, the step then looks for the page (I-1683) |
| F. 21 `4k` | PASS | `/`, a setting, ESC; a line on a key; ESC in the menu; P pauses a replay |
| F. 9 `2h` | PASS | frames of 20 ms and more, 1.5 to 9.5 s after a RESTART, four times: 0 0 0 0 (3 allowed) |
| N. 36 `3` | FAIL (weapon rack), NOT READ (mannequin), twice alike | food holder, drying rack and garden right: two things went on each, the replay's meshes differ nowhere (`drying-rack.jpg`: the run, the replay) |

Closed: T-0748 T-0759 T-0781 T-0955 T-2196 T-1046. Open with evidence: T-0957 (16 `2k`), T-1584 and T-1587 (36 `3`). T-0755 was closed before.

## Round 36 step 3: the script looks in the wrong place

The new weapon rack's slots stood at z -716.24 and the mannequin's trigger at z -716.09; the script looks within 5 m of z -711, so both are just outside (5.2 and 5.1 m). For the rack it took an older one of the save at z -713.95, which holds a thing (id 44) already: one thing went on, a second did not. For the mannequin it found nothing. So nothing is told of a fault of ours, and nothing of armour in the replay either. The pictures after the first thing look away from the rack, for the same reason: by eye they prove nothing.
To mend: take the slots and the trigger of the building just made (the list before and after `up`), not those within 5 m of the plot; stand from there.

## The held reports

44 `4k` won't play while reports are held, as it deletes what is held, and the copy held 20 older ones (24 to 31 December). They stood aside in another folder during the round and are back, 42 files, each the same by its sum. The next tester needs the same, or somebody decides they may go.

## New

- I-1682: in Edit HUD > Inputs the hover hint lies over SURE? and over the message after F5 (`hint-over-sure.jpg`, `hint-over-message.jpg`).
- "The saved window size was 1920x1080" came at every start: known, not touched. It is also why each round ends with exit code 1.
