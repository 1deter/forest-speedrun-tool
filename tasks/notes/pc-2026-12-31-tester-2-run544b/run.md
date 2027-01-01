# Version 544, second part: T-2273, the 100% list, loads, the bomb's shaft, sitting 4c. tester-2, 2026-12-31

Dev build of 12c6e9cb0 (it calls itself v0.24.543), test copy 2, slot 5 (list looked at three times: ANONYMOUS), `alone` held, `play-hands.py`, 26 pieces, two restarts, no crash.
Reports, uploads and sends off, website a local one, token empty. About 35 minutes from the first start to the end.

| Step | Result | Seen |
|---|---|---|
| T-2273 A1, own burning axe, a run with empty hands | **FAIL** | Cave 2. PLAYER and FREE CAM: red-brown light on the rock at the right, not there with empty hands. FREE CAM to the watcher's place: the whole flame hangs in the air, the rock round it lit (`axe-own-flame-in-replay.jpg`). Weaker than before WATCH, so one of two lights is off. Again in round 27's step on the surface, zoomed out and FREE CAM (`axe-round27-surface.jpg`) |
| A2, ESC while it burns | PASS | Flame and light there in the first picture after ESC, as bright as before; a swing takes the light with it, it comes back |
| A3, a run with a burning axe | PASS for the runner's axe | It burns and lights the cave as in the run, watched with an own burning axe and with empty hands (`axe-run-burning.jpg`). With the own axe burning, its flame hangs beside him zoomed out: A1's fault |
| A4, out or away | PASS | Burnt out after the replay, and put away after it: no flame, no light of it left. During a replay: not played |
| A5, torch or stick | not played | |
| A6, the log | PASS | No `Held lights: not found` line |
| T-0775 (I-1717) | PASS | 1024x768, the shipped list and an own one of 45 groups of 14. 46 single notches and the end, each read as text and as picture: every column's top has its group's heading with a row under it, no half row at the top; the groups' last rows go by in notches 36 to 41 (`hundred-notches-36-to-46.jpg`). The seats' column (1A to 11E) has no groups, so no heading, as before |
| Clean start, Quick load, Full load | PASS | Each stands at its place, waits for the first move, then walks 3 m. No error or exception of the plugin's own in the logs of the three starts. The game's own: `SteamAPI_Init() failed` (a copy started from its exe), once `CraftingCog is inactive` |
| Part B, the bomb's shaft (I-1719) | READ | **The game's own throw marker**: see below |
| T-1354, bags over a save and a load | PASS | Rocks, most / held: before the save, after it, after the load. No bags 5/5, 5/5, 5/5. Both bags 10/10, 10/10, 10/10. No "refused" |
| T-1187, the recordings | PASS for the recording and the lighter | Cave 2, a recording of 21 s, the lighter lit in the middle; own lighter lit, WATCH from its row: dark, lit, dark as recorded, in PLAYER and FREE CAM; after ESC the own lighter still lit (`recording-own-lighter-2x.jpg`). Own axe and bomb: still wrong, above |
| T-1183, round 27 step 4 | its lines PASS, one picture FAIL | Six lines pass, the flashlight came to the hand this time. Lighter, burning axe, swing and flashlight in the replay as in the run. With an own burning axe its flame hangs in the air (I-1718) |

## Why the axe's flame stays (read live while it burned)

There are **two** lights, and the mend looks at the wrong one:

- `BurnableCloth._firelight` = `.../AxePlaneHeld/WeaponFireSpawn/WeaponFire(Clone)/Light`. It never leaves the body, so it was off already.
- The flame that leaves is a root object `Fire` (ParticleSystem, FireParticle, `weaponFireParticleController`) with **its own child `Light`**. Nothing under the body leads to it, and `_firelight` doesn't hang on it, so `LooseOff` returns at "is a child of the body".
- What ties the two: on `Fire`, `weaponFireParticleController.weaponFollowTr` = the axe's `WeaponFireSpawn`, `weaponFireGo` = its `WeaponFire(Clone)`. Both are under the player's body.

So: every `weaponFireParticleController` whose `weaponFollowTr` is under the body; its lights and renderers off. Not tried.
T-2273.md says the light's place was inferred, not read: this is the reading.

## Part B: the pale shaft

- With the bomb the scene has two drawn things more than with empty hands (`drawn-empty.txt`, `drawn-bomb.txt`): `HudGui/Gizmos/RangedWeaponHitGroundTarget`'s `Cylinder` (the shaft) and `Quad` (a white ring at its foot). That is the game's mark for where a throw will land.
- Its two renderers off by hand: shaft and ring gone. On again: back (`bomb-throw-marker-2.5x.jpg`). `SetActive false` on the object doesn't hold: it is on again at once.
- It moves with the camera: in FREE CAM turned by 20 degrees it stood at (-190.8, 51.8, 1012.1), before that at (-197.4, 50.7, 1010.2). So the game aims with the replay's camera.
- No replay, bomb in the hand: the same shaft and ring. The plugin makes nothing of it; it only doesn't hide it.
- A line `HudGui/Gizmos/RangedWeaponTrajectory` (LineRenderer) is there too; it was not seen in a picture. The other throwables may show the same mark: not tried.
- B3 (the bomb's object off, its children) and B4 (its Point light) were not played: the marker explains the shaft.

## Not certain, and how it was done

- The axe's fuel was set to 900 for A3, so that it burned through both replays; in A1 and A2 it was the game's own.
- A spot's wait for the first move holds the time: an axe can't be lit there, light it before.
- 100% list: at notch 13, 40 and 46 a row that had gone comes back for one notch (ROLL above TO, FLO above UNI, FLA above CO). The note's "one heading lower for a notch" may be this. Not filed.
- In round 27's `own-fire-before` no flame is seen though the axe reads as burning; it is there in the picture after the replay.

## Left

T-2273 A5 (torch, stick) and A4 during a replay, after a new mend, with A1 again. Nothing else of 4c.

## The PC afterwards

Game closed by the script, no lock held, `game-copy.py off` run, Steam runs. Slot 5 was saved twice for T-1354: the script put it back, then `keep-saves.py back`: 0 of 48 files changed (backup `C:\Users\user\Documents\Claude\keep-saves-544b-1798756643`, kept). Window size read after it: 2560x1664.
`play-hands.py` names two PROBLEMs: slot 5 changed (my saves) and the app's own copy of the window size, 1920x1080. Own list file, spots and recording are gone.
T-2852 stays `built`: tasks.py refused `confirmed` for tester-2's evidence. T-0775 and T-1354 are confirmed.
