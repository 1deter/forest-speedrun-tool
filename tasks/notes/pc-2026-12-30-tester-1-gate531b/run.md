# The gate of v0.24.531, second part. "tester-1", 2026-12-30, from 14:19 UTC

Main install, no other game open, Steam closed, test settings first, slot 1 of saves folder 0 (a copy of its slot 5), ANONYMOUS seen before every load.

## A. The photo cache and slow Quick loads (I-1626), old build beside new

Dev builds of 1a96043bd (v0.24.530) and c4a7134a8, the same way on each, the save as it is (no racks): Quick loads, one Full load, a new state, Quick loads.

| | v0.24.530 | c4a7134a8 |
|---|---|---|
| Quick, `in place`, before the Full load | 222 (the first), 162 to 170 ms | 162 to 169 ms |
| Quick, `in place`, after it | 159 to 164, later 170 to 172 ms | 159 to 165 ms |
| the whole `restore`, before | 0.44 to 0.45 s (first 0.55) | 0.45 to 0.48 s |
| the whole `restore` of a state made after the Full load, one after the other | 0.53, 0.81, 1.06, 1.30, 1.55, later 3.41, 3.73, 3.86 s | 0.55, 0.79, 1.06, 1.30, 1.57 s |
| `pickup(s) taken since the capture stay away` at those | 1971, 5213, 8470, 11732, 14902, later 38590, 41705, 44775 | 1897, 5205, 8521, 11815, 15070 |

- **Not new:** 226 at (130.6, -122.0, -155.6) is noted as taken about 500 times a second from the Full load on, in both builds (`PickupKeeper.TakenList.Count` 15829, 3 s later 17337; at the end 49046).
- **It makes loads slower, by the whole time, not by `in place`:** about 0.25 s more with each load, without end. A state made BEFORE the Full load stays fast (0.46, 0.48 s with 44775 noted).
- A 9 s run on v0.24.530: `Replay world: the run changed 3869 pickup(s), 0 bush(es), 0 tree(s); 0 found here now ... Not here yet: pickup 226 at (130.6, -122.0, -155.6), ...`.
- Session 1's 213 to 262 ms `in place` after the Full load did not come here on either build; its state held 408 components against 357 before, mine had no racks.
- Only the new build says `Rack copies: 17 place(s) on weapon racks not hung anew ...` after a load.

## B. The book, one new run of 1:39 on c4a7134a8

Real W starts the clock, real R puts him back into the wait, real W again. The book opened and its pages turned by the game's own calls (a real `B` did not open it), the arrow moved by the bridge. WATCH paused at the live pictures' moments. Real ESC.

| Step | Result |
|---|---|
| T-2259, 1 and 2 | PASS: FURNITURE's four plans, FIRE's three, SHELTERS' SMALL CABIN, index STATS and FURNITURE: outline and tint as live, lilac, orange and yellow (`outline-live-replay.jpg`). Jumps back and forth, 0.1 s after each: right |
| T-2260, 1 and 2 | PASS: `Tab` and both mouse pictures in place and size as live, the arrow over them; gone on SHELTERS, with the book closed, in third person (`keys-live-replay.jpg`, `jumps-third-size-esc.jpg`) |
| T-2260, 3 | jumps into the page and out: PASS, right at once. World prompts: below |
| T-2260, 4 | PASS: 1280x720, still on their places; 1920x1080 at once back |
| Real ESC | PASS: his own game goes on, no menu, time x1 |

`Replay prompts: 6 recorded, 6 kind(s) of icon to copy (SpriteAction, LabelActionBig text, LabelAction text, SpriteActionBig, LabelActionAltBig text, LabelActionAlt text).`
`Replay book: copy made, 1035 renderer(s), 522 text(s), 44 change(s) recorded, 150 part(s) placed, 83 lit, 14 coloured.`
`Replay camera: off - Esc, at 77.33 s; view put right before drawing by 0.00 m at most.`
No new warning or exception.
