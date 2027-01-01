# The sittings that are left, each of 2 to 5 tasks

Brought up to date 1 January 2027, after sitting 12. Sittings 2a to 12 are played; their rows, and how each was played, stand in this file at 8477b9a17
(`git show 8477b9a17:tasks/notes/hand-sittings.md`) and in the testers' notes. What is below was put together from the tasks' notes, their evidence and the rounds' own
lists, not tried in a game: a line that fails is this page's fault. Note it, do the step by the mouse, go on. One sitting is one tester and one start.

**121 of the plan's 532 checks are open:** 93 a tester can play alone (the sittings below), 1 is seen and waits only for a reader (*Read and close*),
6 need something a tester has not (*Apart*), 21 have nothing to play. T-2284 and T-2285 are not in the plan; their last steps are in 13.

## The same for every sitting

1. With every game closed: `scripts/keep-saves.py` into a new folder. Uploads, tokens and the local site are `play-hands.py`'s own work. Name the build by its commit.
2. `python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000 --alone` in the background (with `--run-file` too where a row wants an official run: 16's T-0953 and T-1358, 27's T-0295). It asks for a look at the slot list: ANONYMOUS, then `play-hands.py ok`.
3. First piece: the head of `pc-2026-12-31-tester-2-menu1/tools/2.py`, down to `r.window(*m.BIG)` (the helpers `G(module, field)`, `fr`, `find`, `clk(name, text)`, `K(scan code)`).
   They stay for the later pieces. Then add (films and WATCH need the practice file, so not with `--run-file`):
   ```python
   x=r.shared("replays"); B=r.shared("buildings"); E=r.shared("edit_hud"); add=r.shared("side_by_side").add; equip=r.shared("side_by_side").equip
   ```
4. In a piece: `m.typed(r,"open settings keys")` opens a page, `x.watch(r,"<spot>")` / `x.leave(r)` a replay, `b(add(29,2))` gives two timed bombs, `b(equip(80))`
   puts the axe in the hand, `step("38_hit_broken","2")` plays a round's own step, `r.said(mk)` is the log since `mk=r.mark()`.
   Scan codes: ESC 01, ENTER 1c, BACK 0e, CTRL 1d, A 1e, K 25, F2 3c, `/` 35, SPACE 39, W 11.
   Items: flashlight 51, rock bags 282 and 214, axe 80, stick 57, rock 53, cloth 33, booze 37, sap 104, feather 42, meat 123, arrow 83, bow 79, molotov 71, bomb 29, dynamite 175, lighter 48.
5. "Same moment" = the replay paused and put to the run's clock: `side_by_side.film(...)` then `beside(...)` does both, as in round 27's `lights`.
   A page whose rows are asked for by number may answer with a type's name only (`settings._frame.S`): scroll by single notches and look at the picture.
   Real letter keys don't always reach the game (a tester opened no bag by one): the bag is `call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory`.
   `x.calm` and most rounds' steps switch God mode on and enemies off. Where health or a death counts: `r.cheats(GodMode=False, NoEnemies=False)` first.
   SURE? lapses after 3 s: its two clicks belong in one piece, with no picture between them. The Dev build's own rows (RECORDINGS, PERFORMANCE) are on the Developer tab.
6. A task is done when every line of its row was seen. Then record it `--by tester-2` and set it `confirmed` (a second copy's results count: author, 2027-01-01); a row seen in part stays open, its evidence says what is left.
7. Stop after about ten minutes of game or when something needs working out: the rest goes to the next tester with one line why.

**Order.** *Read and close* first, without a game. Then G to L (filmed beside the run; denis need not be there nor be told before), 13, then by number. L, 14, 15, 17, 18, 19, 21, 22, 23, 24, 25 and 28 to 33 use the real
mouse and keys and need the PC alone (`--alone`), and so does any row that is played by hand. A round's command and the hands are two starts: play the command first, the hand's rows if there is time.

| Sitting | About | Tasks |
|---|---|---|
| G | the bag, the book | T-1193 T-1523 T-2290 |
| H | the map, the pause menu, the dial | T-1225 T-1671 T-1224 |
| I | under water, the bag by the mouse | T-1219 T-1194 T-1281 T-1291 T-1282 |
| J | hands and clothes | T-1080 T-1184 T-0977 T-1296 |
| K | night, the ghost, the preview | T-0979 T-0982 T-1221 |
| L | prompts, things thrown | T-1192 T-1366 T-1195 |
| 13 | small steps left of closed and new checks | T-2875 T-2284 T-2285 T-1179 |
| 14 | lists and sizes by the mouse | T-0774 T-0512 T-1053 T-0752 T-0593 |
| 15 | ONLINE and the site | T-1101 T-1355 T-2197 T-2310 T-0399 |
| 16 | what a run measures | T-0953 T-1603 T-1358 T-1424 T-1712 |
| 17 | plants taken and cut | T-1223 T-2295 T-2153 T-1228 |
| 18 | the lab and the smaller things | T-1210 T-1220 T-1213 |
| 19 | sky, pictures, a cutscene | T-1212 T-1218 T-1215 |
| 20 | far from the watcher | T-1226 T-2010 |
| 21 | water and birds | T-1255 T-1214 T-1598 T-1258 T-2331 |
| 22 | fire on animals, food | T-2270 T-2311 T-2296 |
| 23 | hit by a cannibal | T-2251 T-2252 T-2297 |
| 24 | every building | T-1586 T-1588 |
| 25 | loads and the camera | T-1384 T-1422 T-1626 |
| 26 | old runs | T-1344 T-2329 T-1551 T-1626 |
| 27 | beside ModAPI | T-0246 T-1280 T-0295 T-0308 |
| 28 | updates and the switch | T-0990 T-2198 T-1387 |
| 29 | a gamepad's steps without a gamepad | T-0700 T-1970 T-0996 T-2199 |
| 30 | a send that goes nowhere, co-op, a long fight | T-1010 T-1613 T-1363 T-1233 |
| 31 | the lab in replays | T-1211 T-1582 T-1368 |
| 32 | settings and buttons by the mouse | T-1066 T-1601 T-0954 T-0750 |
| 33 | buildings hit and mended | T-1589 T-2152 |

## Read and close (no game)

Every line of these was seen, in parts and by several testers. Read each task's evidence against its verify lines (`tasks.py show T-n`) and close it, or write down the step that is missing and leave it open.

| Tasks | Beside the evidence |
|---|---|
| T-0789 | its step 3 is corrected |


Ten more were closed this way on 1 January by a fresh checker; the seven that had a gap are in 15, 31, 32 and 33.

## G: the bag, the book

`play-round.py 28 --only 1 2`. Films: nobody needs to be told.

| Task | Do | What must be there |
|---|---|---|
| T-1193 | the script's step 2 | the book opens on the pages the runner read |
| T-1523 | the same | the book in the hand from its first to its last moment |
| T-2290 | step 1, then T-2290.md 5 | the meat in the own bag as long left as before the replay |

## H: the map, the pause menu, the dial

`play-round.py 28 --only 2m 3 4`.

| Task | Do | What must be there |
|---|---|---|
| T-1225 | step 2m; after ESC look at the own map | the runner's map in the cave, the own one back after it |
| T-1671 | step 3 | the pause menu and OPTIONS as in the run |
| T-1224 | step 4 | the crouch eye beside the dial, run and replay alike |

## I: under water, the bag by the mouse

`play-round.py 28 --only 4w`, then `28 --alone`. Then by hand, one run.

| Task | Do | What must be there |
|---|---|---|
| T-1219 | step 4w; step 4 is in H's notes | air, health and the rest as the runner's |
| T-1194, T-1281, T-1291 | `--alone`, then a run in which a stash or tray is opened in the bag, an item made and an upgraded weapon hovered | the same bag, mat and cards in the replay |
| T-1282 | in that run two timed bombs, and one key really held for over 6 s (a prompt was up for 7 s on 1 January, its longest hold was 1.5 s; T-1281.md 8) | `.run.fpk`; the prompt and its ring to the end, the blasts, the bag |

## J: hands and clothes

`play-round.py 27 --only 1 2 4`.

| Task | Do | What must be there |
|---|---|---|
| T-1080 | step 1 | a swing as far on in the replay as in the run |
| T-1184 | steps 1 and 2 | clothes, armour, blood, mud and the wash |
| T-0977 | a run on the andromeda bridge spot with the lighter in the left hand, WATCH with an empty left hand. If that spot is not to be had on the local site, say so: then it waits for its file | the lighter shows, the swings are whole |
| T-1296 | 27 step 4 with the own torch burning in the hand, judged by FMOD's list as the axe and the molotov were (`pc-2026-12-23-tester3q/run.md` part 4) | its loop is gone while the replay plays and back after it |

## K: night, the ghost, the preview

`play-round.py 27 --only 2n 3g 5`.

| Task | Do | What must be there |
|---|---|---|
| T-0979 | step 3g, and step 2 in J's notes | the player's model, no wire shape |
| T-0982 | step 5 | hands and textures in the preview |
| T-1221 | step 2n | a night as bright as the run's |

## L: prompts, things thrown

`play-round.py 29 --only 1 1f` in one command (it starts the game anew in between).

| Task | Do | What must be there |
|---|---|---|
| T-1192 | step 1 | the prompt and its hold as in the run |
| T-1366 | step 1f | the ring is there when the run is read from its file |
| T-1195 | `29 --only 2`; by hand in a run a stick dropped and picked up again, a log put down, a cut off arm, a blown up rabbit. Seen already: thrower, slingshot, flare, molotov (T-2282, T-2283) | arrow, spear, stick, log and pieces each as in the run |

## 13: small steps left of closed and new checks

Cave family and molotov: pieces in `pc-2027-01-01-tester-2-551/tools`, `-551b/tools`.

| Task | Do | What must be there |
|---|---|---|
| T-2875 | T-1189: a run in which a feather goes on the axe half way (with the bag open: `craft` in `pc-2026-12-25-gate514-c/tools/lab.py`; not `craft(r,(80,104,42))`), WATCH with a bare axe. T-2860: a pot thrown down within 1.5 m of a fire, captured, RESTART three times. T-0894: the Options' BACK made to do nothing, one click on it | the feather from its moment on; the pot lying there each time; the warning in the log and the pause menu closed |
| T-2284 | its step 4: kill the lone cannibal, RESTART on a spot that waits for the first move | three in the wait, they move on with the first move, the lone one wakes at a noise |
| T-2285 | its steps 5 (an arrow, a dropped log, a flare; the bomb was seen) and 6 | as before; no frame over 20 ms at the break that the throw without a run has not |
| T-1179 | a camp that sleeps by itself at night, a spot with a start state 15 m off, RESTART, 15 s, W. Sleepers in the wait are T-1254's: a fault there is its, write it down there | nothing moves before the first key, no sleeper stands |

## 14: lists and sizes by the mouse

`r.window(1920,1080)`, a save loaded.

| Task | Do | What must be there |
|---|---|---|
| T-0774 | the cave's list (an event checkpoint or start on a cave); one pick by DOWN and ENTER in any list | in place, at most eight rows; the pick taken |
| T-0512 | the QA tab's reply box, F2 and F7 pressed with a list open | the letters go into the list or box only |
| T-1053 | a config of an older version, so that NEW LOOK shows, with a second notice beside it; the window's key on two keys | both notices whole; the title's line whole |
| T-0752 | a save with nearly all of the 100% list done, an item of it tracked in the timer | tab and held list whole, the item counts in the timer |
| T-0593 | `play-round.py 56 --alone --only 1k`, if the PC can show a window of 4K | crisp, nothing cut. Not possible: say so, then only the coordinator can settle it |

## 15: ONLINE and the site

A local site with a category and a spot of its own on it: round 1's site (`srcbox`, `pc-2027-01-01-tester-2-545c`), not round 17's, which has no category.

| Task | Do | What must be there |
|---|---|---|
| T-1101 | a long split name on TIMES at 1024x768; a name already used typed in the HUD profile's RENAME; Compare to and WATCH during a run | cut with `...`, never over BEST; the refusal in the same letters as the other lines; WATCH grey and dead, `after this run` once |
| T-1355 | a spot of the site finished, RESTART clicked on ONLINE | the first picture is the start, no finish card |
| T-2197 | T-2197.md 4 and 10 with a full run's spot; 7: one of two spots of one name deleted; 9: Name typed by hand, DUPLICATE on ONLINE, the yes in SAVE HERE's box | as the note says |
| T-2310 | an attempt with a craft, a kill and a building; its page on the local site | its timeline says plain names |
| T-0399 | no game: a valid run bundle of over 4 MB sent to the local site (the site's test sends 5 MB that is no run and is refused). The plugin's own limits have grown since: `src/Data/RunPack.cs` | taken (200), and read back whole |

## 16: what a run measures

The website's parts on the local site.

| Task | Do | What must be there |
|---|---|---|
| T-0953 | a run from a new game with a cave entry, a death and a reload; the overlay's tick in the Perf line | the summary's loads and rows are the log's `Load timing` and `Spikes` lines |
| T-1603 | T-1603.md 9: 60 s with two lines up at the bottom left, 60 s with none | `item cards` in the frame's share, the two files' sizes |
| T-1358 | a passenger found and a drawing taken in a run | both ticked on the 100% list as they happen |
| T-1424 | a fight recorded (`play-round.py 35`), the log's `Replay sounds:` line, the number of sounds and kinds against one of the older fights' (`git grep "Replay sounds" -- tasks/notes`), its WATCH | no method left to reflection or which; as many sounds and kinds; running sounds end. Whether it sounds the same needs an ear: say what is left |
| T-1712 | T-1710.md part 3 with `CaveEntrySkipSweep` on: memory over five trips, an exit at once, a Quick load, a game save (`pc-2026-12-23-tester-1cn/run.md`, *Not tested*). Whether runs ever get it is the moderators' word, not this task | nothing breaks; the numbers written down; off again after |

## 17: plants taken and cut

`play-round.py 30 --only 1 2 3`.

| Task | Do | What must be there |
|---|---|---|
| T-1223 | all seen but one thing: no pickup was ever found by its scene object (0 each time). Two mushrooms, WATCH from 17 m, the log's last sentences (`Views that hold more`, `Another item's scene object`) and what T-1210.md 8 asks for of one of them | the numbers, or why it is 0 |
| T-2295 | step 3: failed twice on 26 December, T-2859 has mended bushes since | jumped back into, the bush lies at once |
| T-2153 | step 3 with a fern: none ever bent in a test; the bushes are seen (T-2859 step 1) | the fern lies as in the run |
| T-1228 | step 1, a fern and a sapling too | their pieces fly; the log names no `CutBush2.CutDownReal` |

## 18: the lab and the smaller things

T-1210.md 8. The lab's things need a save in the endgame: play them with 31.

| Task | Do | What must be there |
|---|---|---|
| T-1210, T-1220 | one run: a trip wire, water from a collector, sap, a crane, a zipline, a rock thrower, the lab's card reader, button door and slide show | each in the replay at its moment |
| T-1213 | T-1210.md 5: a rabbit put into a cage and taken out in a run; the rest is seen | in and out at its moment |

## 19: sky, pictures, a cutscene

`play-round.py 29 --only 5 5d` first; `40 --main --only 2` for T-1215 (the save of 31).

| Task | Do | What must be there |
|---|---|---|
| T-1212 | a run over dusk, rain at a cave's mouth, a swaying tree, the replay at other speeds | clock, rain and light as in the run |
| T-1218 | a tape in the camcorder, two drawings, a map piece looked at | the film from its start, the same pictures; the own camcorder plays after ESC |
| T-1215 | a real cutscene in a run (Timmy's pickup, Megan or the vault door) | its people and props there, gone after ESC |

## 20: far from the watcher

`play-round.py 31 --only 1 1t 1r 1s`, `32 --only 1`.

| Task | Do | What must be there |
|---|---|---|
| T-1226 | T-1226.md: pause at once after a jump, x0.1, a dragged playhead, FREE CAM 100 m off; 3's rest, 6 on a rock and a cliff; 7 | near things in within 2 s; he stands where he stood; sounds: their count and level, the gates of T-2814 have the way |
| T-2010 | 32 step 1: the boulder missing 830 m off (I-1307) is mended by T-2846 | the boulder stands |

## 21: water and birds

`play-round.py 39 --only 1 1s 2 3`.

| Task | Do | What must be there |
|---|---|---|
| T-1255 | steps 1 and 1s; swum through a shark's copy with the own body | fish and sharks beside the run; no harm |
| T-1214 | step 3, the glider: on 26 December its frame was still round the runner 0.4 s after the ride (`rounds-tester-2-2026-12-26b.md`); raft and sled are seen | it lies where it was dropped, from the run's moment on |
| T-1598 | one try: God mode off, in the sharks' water in a run until one kills him | the run's time ends at the death. No shark comes: say so |
| T-1258 | step 2 | birds and geese beside the run |
| T-2331 | step 2 with motion blur on in the game's options, own birds near | no smear or hole where an own one is hidden |

## 22: fire on animals, food

`play-round.py 34 --only 2` lights the nearest animal, a turtle last time, which showed no flames: stand beside a deer first, or light one by hand.

| Task | Do | What must be there |
|---|---|---|
| T-2270 | an animal set alight in a run | it burns in the replay as it did |
| T-2311 | that one's times read; one lit twice | out within 0.3 s of the run's |
| T-2296 | T-2296.md 5 and 9: a burnt and a cooked piece looked at from 2.6 m with `S.tilt(40)`, one eaten; a rack's food done (about 500 s), RESTART | the look fits the number; the finished food is there again as captured |
| T-2292 (not closed here) | T-2292.md 5, 6, 8, 9; `34 --only 1 1e` has most of it | as the note says. 11 is for an ear |

## 23: hit by a cannibal

God mode off and cannibals on: `r.cheats(GodMode=False, NoEnemies=False)`. `play-round.py 35 --only 6` first.

| Task | Do | What must be there |
|---|---|---|
| T-2251 | a cannibal near him in a replay and in noclip | the own skin clean after ESC |
| T-2252 | a run in which one hits him, paused at the hit | the red edge as in the run, nothing of the own one |
| T-2297 | a run that begins in Cave 2 on a save with no death yet and holds the first death | in Cave 2 from its start on, and after the wake-up |

## 24: every building

`play-round.py 37 --only 1`, a long one; in another start `37 --only 2 2b`.

| Task | Do | What must be there |
|---|---|---|
| T-1586 | step 1 | each kind from its moment, once |
| T-1588 | steps 2 and 2b. WATCH's longest frame was 424 and 550 ms on 27 December, the limit is 300: a fail stays a fail. T-1588.md 8 and 33 beside it | under 300 ms; the unlit stick gone under the fire (T-2611); five stones stay |

## 25: loads and the camera

| Task | Do | What must be there |
|---|---|---|
| T-1384 | `bug-hunt-in-game.md`, bcb11fab (a downloaded run spot whose start arrives later) and fc712b53 (two spots around Megan's transformation) | the log lines named there |
| T-1422 | a save in the endgame (the one of 31), a load left half way; Edit HUD: a value dragged and F2 pressed with the button held, a new start | nothing lost; the value where it was dropped |
| T-1626 | T-1626-in-game.md 5 (a rope, a raft), 6, 7, 9, 11, 12; `27 --only 3r 3o` has 6 and 11 | the view where it was, no shaking |

## 26: old runs

Runs of before 22 and 24 December: none is left in copy 2. Look on the main install (`--main`, tester-1, its own rules; WATCH only, no such run leaves the PC, no runner's name in a picture). None there either: say so, then these can't be played.

| Task | Do | What must be there |
|---|---|---|
| T-1344 | T-1344.md 9 (8, the book, is mended and seen: T-2276) | as before |
| T-2329 | T-2329-in-game.md 8 | `HIT BY AN ENEMY` |
| T-1551 | a run of before v0.24.497 beside a building; besides, on any new run, bar and HUD over an icon and another window size | the own house icons as before, no error; bar and HUD over the icons |
| T-1626 | a run of v0.24.499 or before (its last line) | `0 body place(s)`, it looks as it did |

## 27: beside ModAPI

The game copy only, files put back after: round 43 in final-test-plan.md.

| Task | Do | What must be there |
|---|---|---|
| T-0246, T-1280 | install.ps1 on a copy with ModAPI, the first start by ModAPI's own Start | the overlay runs at once, no restart notice; the plain game starts after |
| T-0295, T-0308 | UltimateCheatmenu over the overlay, a second plug-in dropped in, a run with the run file alone | both named at the title and in the run |

## 28: updates and the switch

`play-round.py 42 --only 2 3`, Steam open, then closed (never while another tester's game runs).

| Task | Do | What must be there |
|---|---|---|
| T-0990 | ENTER in the switch's box by hand. Seen whole by tester-1 on 31 December, but the tool takes only tester-2's word, so once in copy 2 | one game, no console window, BepInEx loaded; the two thin rules |
| T-2198 | T-2198.md 7 and 8 | Enter does the one action; `UPDATES NOT` ... while it downloads |
| T-1387 | an update with ModAPI in (after 27), one while a run is going, the site's installer after a download | it arrives, the run is not touched |

## 29: a gamepad's steps without a gamepad

Sent over the bridge: `axis Vertical -1 0.2`, `press Take`, `press Back`. That a real pad is read stays unproved, the task says so itself.

| Task | Do | What must be there |
|---|---|---|
| T-0700 | T-0700.md 1 to 10 | as the note says |
| T-1970 | T-1970.md 4: GAMEPLAY, CONTROLS and the pause menu's Options; 1 to 3 were seen | one row lit at a time |
| T-0996 | a step on to a slider of the game's Options; left and right by `axis SetOption 1 0.2` (not tried, T-1039) | our thumb lights, moves and the number follows |
| T-2199 | T-2199.md 6, 8 (Edit HUD's list and typed lines) and 9 | nothing behind the line moves |

## 30: a send that goes nowhere, co-op, a long fight

The stand-in only, never a real key, never speedrun.com: `python scripts/fake-src.py`, in the test config `[Network] DevSrcApiUrl = http://127.0.0.1:8767` and `[Site] SpeedrunKey = standin1234` (docs/bridge.md). Without the log line `SrcSend: Dev override` send nothing: `srcbox` would send for real.

| Task | Do | What must be there |
|---|---|---|
| T-1010 | each state of `docs/mocks/T-1010.html` at 1080p; the one real send was done on 20 December | as the mock |
| T-1613 | SEND TO SPEEDRUN.COM on the Runs tab (not `srcbox`, that is another box): a finished run picked there, its category with a speedrun.com source, key and Finished runs tick set | white at rest, the menu's gold under the mouse |
| T-1363 | a co-op game hosted alone: a run that recorded cannibals, WATCH with live ones near; wait, hit and replay are seen | the live ones stay and go on |
| T-1233 | a fight of over ten minutes: round 35 step 3; its 90 s stand in the script, so a longer one needs the script changed first (God mode on) | its enemies are there to the end in WATCH; the log names no cap |

## 31: the lab in replays

A save in the endgame, which copy 2 lacks: the main install's slot 1 (`--main`, its own rules). `play-round.py 40 --main --only 1` first.

| Task | Do | What must be there |
|---|---|---|
| T-1211 | 40 step 1, never read; a keycard door and one endgame device in a run. 40 step 1o was played on copy 2 (`pc-2027-01-01-tester-2-8/output.txt`): a crate pair, no suitcase, no verdict: judge its picture or play it again there | each moves or lights at its moment, as before after ESC |
| T-1582 | a run that opens a shut sliding door of the lab and leaves it open; gate, rack and suitcase are seen | WATCH: shut at 0 s, opens at its moment, shut after a jump back; open after ESC |
| T-1368 | a Keep loaded spot in the lab, a run that rides a lift, WATCH past the ride, RESTART; the rest is seen | the replay is off and the lift stands as at the start |

## 32: settings and buttons by the mouse

The run file alone for its part of T-0954 (`play-round.py 1 --only 5s`).

| Task | Do | What must be there |
|---|---|---|
| T-1066 | FILTER, MOUSE 1, MOUSE 2; both buttons on foot and with the window open; the rows on Settings > KEYS, FLY. The freecam in a run that forbids it can't be reached (T-1066.md) | MOUSE 2 brings the shape back, one log line; nothing on foot or under the window |
| T-1601 | Views > REPLAY > Auto-hide bar clicked off, WATCH 10 s; clicked on, WATCH again; the rest is seen | the bar stays; the bar goes |
| T-0954, T-0750 | GENERAL in the run file; then linked: a local site (or a stand-in) that answers `GET /api/runner/src` with a made-up name. Read in the code, never tried: if it does not go, a real account is needed after all | NAME with a grey SPEEDRUN.COM before it, not typed; MY RUNS ON THE WEBSITE OPEN |

## 33: buildings hit and mended

Loads over the bridge, hits by hand. Done already: cross, wall, a raft rowed and then hit, a houseboat on land.

| Task | Do | What must be there |
|---|---|---|
| T-1589 | a lit fire, hit; an axe run watched again after the save from before it is loaded; a raft hit, left still, then steered; a weapon rack hit, a weapon hung on it, hit again | as T-1588.md step 23 says |
| T-2152 | T-1588.md 36: a cabin on a raft that floats, a part knocked off, the game's own `Repair()`, 26 looks | no mesh missing |

## Apart: what a tester alone can't settle (6)

| Needs | What | Tasks |
|---|---|---|
| denis's eyes or word | COMPARE by eye; the mock's thin rule between the last split and the clock (the timer has none); bare split names with every column off: keep? | T-0037 T-0742 T-1273 |
| a practised hand | a real log boost at Cave 6, named in the log and on the run's page | T-0268 |
| an ear | 29 step 3: a run's own sounds once each; 34 step 1: the crackle | T-1196 T-2292 |

## Nothing to play (21)

| | What | Tasks |
|---|---|---|
| nothing to play | T-0909: its unit test holds it. T-0732: unused code, one piece left (I-0570). T-1890: a comparison with an old build that can't be made any more | T-0909 T-0732 T-1890 |
| closes with the others | the test of the whole tool, the redesign's frame, 16 joins of releases | T-0227 T-0712 T-1349 T-1481 T-1521 T-1571 T-1594 T-1600 T-1607 T-1616 T-1771 T-1772 T-2092 T-2094 T-2095 T-2096 T-2099 T-2101 |
