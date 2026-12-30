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
| T-2260, 3 | jumps into the page and out: PASS, right at once. World prompt: the berry's key before the book as live; one AFTER the book was not looked at |
| T-2260, 4 | PASS: 1280x720, still on their places; 1920x1080 at once back |
| T-2260, 5 | bag open and shut as live, no new warning: PASS. No item was pointed at in the bag. The recorder's cost was NOT measured: `cost.py` of session 1 reads the racks' calls, not the recorder; the one of gate530b is the right one |
| Real ESC | PASS: his own game goes on, no menu, time x1 |

`Replay prompts: 6 recorded, 6 kind(s) of icon to copy (SpriteAction, LabelActionBig text, LabelAction text, SpriteActionBig, LabelActionAltBig text, LabelActionAlt text).`
`Replay book: copy made, 1035 renderer(s), 522 text(s), 44 change(s) recorded, 150 part(s) placed, 83 lit, 14 coloured.`
`Replay camera: off - Esc, at 77.33 s; view put right before drawing by 0.00 m at most.`
No new warning or exception.

## C. T-2261 step 4: the taken berry PASS, a blemish beside it

One bush (828.1, 97.7, -706.6), three berries (TwinBerry, id 112), each a pickup of its own with its own mouth picture, all three listed at the same place.
Taken with a real, held `E` (1.3 s; 0.15 and 0.5 s did nothing); it is eaten, the bag stays at 22. One was taken before the run, one in it, one stayed.

- **Live:** the taken berry's mouth is gone, the untouched one keeps its own. So session 1's mouth after the take can be an untouched berry's; its own bush was not looked at again.
- **Replay:** before the take both mouths and the key as live; after it the taken one's is gone, **and the untouched one's too** (`berry-live-replay.jpg`, `f3-far-after`, `g2-shut-far`). Bar back: both again. Forward: gone.
- **Read in the paused replay after the take:** the untouched `Twinberries_01` has its renderer off and its mouth no mesh, so its berries are gone as well. In the watcher's own world the berry of the run was already taken, and the one left at the same id and place was hidden for it. With all three standing (after a RESTART from a state) not looked at.
- After real ESC his own berry stands, drawn, with its mouth. The next bush kept its three berries drawn in the replay.

`Replay world: the run changed 1 pickup(s), 0 bush(es), 0 tree(s); 0 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall. Not here yet: pickup 112 at (828.1, 97.7, -706.6)`

## Left

- The recorder's cost with the crafting page open (T-2260 step 5) and a world prompt after the book (step 3).
- T-2802 step 1 filmed over RESTART: not begun.
- The first start of the game by the script failed once (`game threw NullReferenceException` from the launch tool, the game not loaded); the second went. Two starts must not follow within seconds: the first one's clean-up still ran.

## The PC put back

Settings, plugins, updater equal to the files found (117, 4, 1), v0.24.530's released files in; my Slot1 removed, saves equal to the copy from before; "window size: the author's window size is 2560x1664, as it was"; Steam started again.
