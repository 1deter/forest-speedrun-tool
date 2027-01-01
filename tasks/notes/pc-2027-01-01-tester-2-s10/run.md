# T-2282 in game, and what was left of T-1195: tester-2, 2027-01-01 (sitting 10)

Dev build of ea7d57306 (calls itself v0.24.549), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, sends off, new recordings. All printed: `output.txt`; pieces: `tools/`, sent by `tools/do.sh <piece>`, a run's file read by `tools/look.sh <spot>`. Pictures: the run left, the replay right, unless said otherwise.

| T-2282 | Result | Seen |
|---|---|---|
| 0 | PASS | `Replay things: watching ... fireProjectile ... MultiThrowerProjectile.InitProjectile.` and `Replay fires: watching what burns (4 hook(s)).`, no `not found` in either |
| 1 | PASS for what was seen | One line each: `o\|0\|15.978\|MTP_BombTimed` (`blew` 18.964), `o\|1\|25.071\|RockHeld`, `o\|2\|32.446\|MTP_Molotov`; no `is not shown`. Bomb and rock in the air at the same place (`thrower-rock-bomb.jpg`). Where they came to lie is hidden by grass in the run and in the replay: not seen. The molotov's place: by its fire, step 3 |
| 2 | PASS | `o\|0\|6.400\|SmallRock_Dynamic`, `o\|1\|14.297\|SmallRock_Dynamic`, ammunition 25, 24, 23. The near shot's stone in the air at the same place (`slingshot.jpg`, row 3); lying in the grass it is not to be seen in either |
| 3, recorded | PASS for the fire where the bottle broke | Shot: `flame\|Fire\|lit\|14.269`, `gone\|21.271`. By hand: lit 12.362, gone 18.365; the bottle's own change to broken 12.438. The field search finds it |
| 3, WATCH played | PASS | The flame at the same place, there and gone with the run's (`fire-played-and-jumped.jpg` first 6 pictures; `fire-by-hand.jpg` rows 2 and 3) |
| 3 / 4, WATCH paused and jumped into the fire | **FAIL** | Fault A below |
| 3, one throw by hand of 4 | **FAIL, seen once** | Fault B below |
| 4, the rest | PASS | 13 jumps over the shot one, 9 over the thrown one: a `Fire(Clone)` only between lit and gone (on at 14.35 and 21.2, off at 14.2 and 21.35). Played in and then paused, it stands still: two pictures 1.5 s apart the same (`fire-by-hand.jpg`, row 1, right). After ESC no `ForestOverlay_Prop` and no `Fire(Clone)` |
| 5 | PASS | Molotov into GreenBush_323: the game had 2, then 3 `Fire(Clone)`; the file has 3 `lit` at three places, none twice; WATCH shows 3, the bush darkens (`bush.jpg`: 1, 2 the run; 3 to 7 the replay; 8 the run, bush gone) |
| 7 | NOT PLAYED | |

No exception, no warning of ours in any piece.

## Fault A: a paused replay that jumps into a fire shows it too small, or not at all

Came back in 3 of 3 replays of the shot molotov (lit 14.269). Paused, jump to 16.0: the fire's object is there and its glow on the grass, no flame to be seen (`fire-jumped-empty.jpg`); `particleCount` 8, `time` 1.7167. On to 19.06 from there: still 8 and 1.7167, still no flame, also 1.5 s later. Straight to 19.06 from before the fire: 16 particles, a flame. Played to 15.8 and paused: a full flame. The run has a full flame at 16.0. By hand the same: jumped to 14.32 a small flame, played to 14.53 a full one.

From the code, not tried: `BurnStage.Light` returns at once while the flame is there, so a jump inside the fire never works it out anew; and `Start` simulates the age as it is, while `ActorFlames.Fade` notes that this flame runs at twice the clock. Burning bushes go through the same lines.

## Fault B: fires beside the bottle's that are not in the run (once)

`e2e-s10-hand3`, the first throw: at 14.3 and 16.2 s the run's pictures show three fires and the plant behind them turning red; the file has one `flame` and no `burn`, and WATCH one fire and a green plant (`fire-by-hand.jpg`, row 1: 1, 2 the run; 3 the replay). At 19.0 all were out and the plant stood. The same throw again (`16.py`) lit one fire, with one in the file. Aimed at a bush (`17.py`): all in the file. What burnt in the first was not read from the game: unknown.

## T-1195, what was left

| Step | Result | Seen |
|---|---|---|
| 3, a molotov by hand | PASS | `e2e-s10-hand3`: one `o\|` line each, 53 and 59 `op\|` lines, three `os\|` lines each (lit, broken, burnt out) |
| 5, over a molotov | PASS for the bottle | 9 jumps, see step 4 above; its fire: Fault A |
| 8, the cost | NO FAULT SEEN, the recorder's own share not measured | 20 arrows recorded; the game itself takes each away 90 s after the shot. `Perf (30 s)`, the second window of each (the first holds the bridge's own work): |

| Standing at the same place, arrows in view | Overlay's tick, all of it | fps |
|---|---|---|
| a run on, 16 arrows falling to 9 | 0.07 ms average, 0.69 the most | 243.9 |
| no run, 3 arrows | 0.03 ms average, 0.38 the most | 247.7 |
| the same spot's second run, no arrow shot | 0.30 ms average, 1.06 the most | 243.4 |

So a whole run's recording with the arrows is 0.04 ms a frame over no run: above 0.02 as a sum, but that is everything a run does, not the thrown things alone. The third line was meant to take the rest away and can't: without arrows it is dearer. It is the first with an earlier run of the spot to compare with, which may be the reason; not looked into. One frame of 151 ms in its first window was a garbage collection.

## Start and Quick load

- One clean start: the only error line is Steam's `SteamAPI_Init() failed`, known for copies. None of the plugin's.
- One Quick load (`restore e2e-s10-ql`, 43 m away): `done in 175 ms`, `problems 0`, back at the place of the capture to the centimetre.

## Left

After a fix of Fault A: T-2282.md 3 and 4 again, paused jumps to 0.5, 1.7 and 4 s into the fire. Fault B: more molotovs by hand near plants, `type FireParticle` and `FireDamage.isBurning` read while it burns (`17.py`). T-2282.md 7. The thrown things' own share of the cost.

## The PC afterwards

Game closed by the script, 14:16, about 30 minutes after its start. Steam running, not restarted. The saves against `C:\ForestCopies\keep-tester2-0101-s10`: 0 of 48 files differ (kept). Window size 2560x1664. None of the game's options were touched. Copy 2 holds both Dev files of ea7d57306 (the same checksums as the build). Exit code 1: the 1920x1080 line that is known, and one building that was gone already at the clean-up.

## For the next piece

- A molotov by hand is lit by holding the lighter's key for over 0.5 s (`hold Lighter 1.5`), often only at the second hold: `14.py` repeats it until `LightableItemController.fire` is on. A short press brings out the lighter and the bottle flies unlit (`Molotov_unlit`): also in round 29's step 2 and the showcase, which press it.
- Thrown 12 degrees down it lands about 15 m off.
- `lib9.raw` reads a packed run as nothing: `look.sh` unpacks it.
- The Bash shell refuses `deploy.ps1` (execution policy); the PowerShell tool runs it.
