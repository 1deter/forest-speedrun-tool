# PC tester-2, 2026-12-22 from 09:38 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22z-tester2`. Uploads off, speedrun.com key empty.

## PR 129 at adc5551c (main 7c61619f already in it)
- Build checked before looking: both deployed DLLs are byte for byte this checkout's Dev build and carry `adc5551c`.
- **Views > REPLAY, FIRST PERSON, 1920x1080: PASS.** Whole hand and whole lighter in the frame, clear of the left edge; only the forearm runs out, at the bottom left. Same at opacity 100 and 50, hand solid at 50 (meant). CHASE, TOP, FREE: figure, line, markers and houses in the frame. `pr129-first-person.jpg`, `pr129-previews.jpg` (top 100, bottom 50; chase, top, first person, free).
- **e2e --smoke: PASS, 2 of 2** (slot, config values and git unchanged).
