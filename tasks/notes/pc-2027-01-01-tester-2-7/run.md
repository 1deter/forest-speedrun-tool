# T-2276, T-2277 and sitting 7: tester-2, 2027-01-01

Dev build of 247aad249 (version 547 so far; it calls itself v0.24.546), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, address a local site. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`. 06:32 to 06:59 in game, one start.
The recordings of sitting 6 were no longer in the copy, so three runs were made new (`e2e-7-view`, `e2e-7-book`, `e2e-7-words`).

## T-2276.md

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | Own setting 75, 0.1x, the book opening: 720 readings of the replay camera's field of view, 75.0 down to 70.01, 218 falls, no rise, never over 75.0 |
| 2 | PASS | Closing: 840 readings, 70.01 up to 75.0, 226 rises, no fall |
| 3 | PASS | Own setting 95: opening 95.0 to 70.04 between 3.98 and 4.66 s of the run (the run itself: 3.98 to 4.68), closing 70.04 to 95.0 between 7.42 and 8.12 s (the run: 7.43 to 8.25, its last 0.03 degrees from 8.09 on). One way only in both. The page and the cursor on it as in the run (`book95.jpg`, left the run) |
| 4 | PASS | Stepped through both, and a jump to the middle of each from 1 s: 70.01 to 75.0, nothing outside |
| 5 | PASS | `words.jpg`: "Bomb went off" in the runner's sight before the bag, nothing of ours over the open bag (also 1 s later), the words at their place once it is shut. The mat and the cursor are there as in the run (`bag.jpg`) |
| 6 | PASS | The same moment in THIRD PERSON and FREE CAM: the words are there, no bag |

What was read is the field at the bridge's turn in the frame, one reading a frame, not at the frame's end.

## Start and loads

PASS. A clean start; one state by a Quick load (2.3 s with the wait) and a Full load (8.4 s): he stands at the captured place to the centimetre after both. Log of the whole game: no error, no exception. Four warnings: Steam not ready twice, HarmonyX's `isBatchMode`, `FirstPersonCharacter not found yet` at the title.

## Sitting 7

| Task | Result | Seen |
|---|---|---|
| T-1179 | PASS, no sleeper | `camp.jpg`: five cannibals at 3 to 33 m. In the wait, and 15 s later: places, turns and count the same, the picture the same. Log `the world waits with you (time scale 0)`. The first W: time scale 1, all five moved, the clock runs. **None of them slept** (log: 0 sleeping families), so "none standing that slept" was not seen. They stood nearer than the 15 m the row asks for: a patrol, not a camp |
| T-1355 | PASS, but ONLINE's button | Rope: at the capture's place, one hand on the rope, 4.24 m climbed after the first move (`rope.jpg`). RESTART clicked on LOCAL after a finish, again in the wait, and from play 8 m away (`restart.jpg`), and F7 with ONLINE open: camera 0.10 to 0.12 m, body and player 0.0 m from the spawn, time scale 0, finish card gone. **RESTART clicked on ONLINE was not played**: the local site has no spots, so the page has no button |
| T-1340 | PASS | F6, TIMED by the mouse: `STARTS ON FIRST INPUT`. Checkpoint, ITEM (asks "Replace this zone?"), stick typed and clicked. End zone put in the world by three clicks, written to the file. Run (`stick.jpg`): clock from the first key, split at the E (4.444), none as a stick came to the hand, end as he walked into the zone (13.124). An old spot with a start zone: armed at the spawn and 2 m on, running once he walked into the zone. The spot was deleted again on its page |
| T-2329 6 | NOT SEEN | Two tries, 75 s with God mode off: no cannibal hit him. 8 left as the list says |
| T-0953 | NOT PLAYED | time |

One thing in T-1340 left unsettled: in the first run the end came 4 ms after the split. He had been put about 0.2 m beside the zone (x 650.2, its edge at 650; 0.4 m in z), and his place at that moment was not read. Played again 8 m away the end came only at the zone. Most likely he stood in it.

## The scripts

- `removeitem 57` takes every stick, not one. `killallenemies` is no command here. The cannibals of a family were taken away by `destroy` on each of `MutantControler.activeCannibals`.
- `shut()` of `pre.py` right after `ent()` opens the typed line again (the panel still says open while it closes): wait 0.8 s and read first. A spot whose name has a space can't be chosen by `select`: click it.
- `type mutantDayCycle` found none of the camp's cannibals; the list above does. They walk far: read the nearest one's place, go there, read again.
- A box in the spot file is written in half sizes: 2 means 4 m.
- By the game's or the bridge's own calls, not by hand: the book, the bag, a stick to the hand, teleports. By real mouse and keys: RESTART, F6, F7, TIMED, the checkpoint, the zone, W, E, DELETE. The stick was put there by the game's `spawnpickup`.
- The clicks in the spot editor were sent one picture at a time; those short pieces (10, 13) were overwritten as they went and are not kept.

## Left

T-2329 6, T-0953, a sleeping cannibal in T-1179, RESTART on ONLINE with a spot there in T-1355. Then 8a.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Saves compared with `C:\ForestCopies\keep-tester2-0101-547` (kept): the same. Window size read: 2560x1664; field of view stored: 95. Copy 2 holds both Dev files of this commit. The round's one `PROBLEM` line is the known one about 1920x1080.
