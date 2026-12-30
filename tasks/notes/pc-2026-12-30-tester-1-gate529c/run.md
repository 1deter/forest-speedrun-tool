# The gate of v0.24.529, its last parts. "tester-1", 2026-12-30, from 06:53 UTC

Dev build of 531bb2809 (it calls itself v0.24.528), main install, `alone` held, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load,
slot 1 of saves folder 0 (a copy of its slot 5). For comparison v0.24.528's Dev build, made here from 889bc2f61.

## Round 7 `--alone --only 1 2`: 12 pass, 1 FAIL (2d, waived)

- 2e 109 hitches in the log and on the site; 2f 3 frames of 200 ms and more, 0 long frames with no row.
- 2d 204 ms: a garbage collection (`GC x1 (GC frames 204 ms avg, 204 max)`, overlay tick 5.27 ms at the most in those 30 s). It was 39 on v0.24.528 and 130 on 0ba55c948.
- 1b 23 ms.

```
Finish frame: 22.7 ms (scripts 1.5, physics 15.7, drawing 5.6; ours 16.5); before it the longest 9.5 ms; after it the longest 6.1 ms; the card was prepared.
Finish frame: 26.4 ms (scripts 2.1, physics 21.9, drawing 2.7; ours 21.1); before it the longest 10.7 ms; after it the longest 8.7 ms; the card was prepared.
Upload: performance summary of 'e2e-r7-sent': 109 hitch(es) (over 2.5x the median, 4.0 ms or more above it), 0 load(s), GC x7.
Upload: 20261230_070615_000_e2e-r7-sent.foseg.fpk sent packed, 5238 KB as 481 KB.
Upload: 20261230_070615_000_e2e-r7-sent.foseg.fpk -> 1 new, 0 already on the site.
```

## Session 2, step 2, trees by hand: loading back PASS; loading the felled state over it FAIL, the same on v0.24.528

Two trees 13 m apart: a maple hit once, one chunk out and one cut to 3; a thin pine whole. All over the bridge, no real axe.
- Notch captured, both felled, Quick load, then Full load: the maple stands with its notch, the pine whole, one model each; 110 m away and back, four pictures: nothing flickers.
- **Half cut tree, then the state with it felled is Quick loaded over it: it goes on standing, over a second stump** (2 of 2 here, 1 of 1 on 889bc2f61: `half-cut-new.jpg`, `half-cut-old.jpg`). A Full load of the felled state: down.
- The whole tree goes down in that Quick load, but without its stump, on both builds; none after the Full load either.
- In the log of the Full load of the felled state, once: `KeyNotFoundException: A Pool with the name 'Trees' not found` and `GameObjects can not be made active when they are being destroyed`. The first is the known one of a Full load (docs/game-notes.md, the gates of v0.24.515 and .516); of the second I found no word.

```
trees: 1 half-chopped as captured (0 waiting for their view)
trees: 2 regrown (not cut at capture), 1 half-chopped as captured (1 waiting for their view)
NatureKeeper: 1 tree(s) chopped again as captured (0 still waiting).
TreeViews: 1 destroyed model(s) taken out of the trees' pool, 0 tree(s) stood with no model, 0 have one now (0.2 ms).
trees: 1 destroyed model(s) taken out of their pool
```

## Session 2, step 3, RESTART's first press: PASS

Real W, two old text runs there each time. Frames of 6 ms and more round the press, the longest (the first is the first press after the game's start):

| Build | Presses | after RESTART, ESC, 5 s, ESC |
|---|---|---|
| 531bb2809 | 34, 11 ms (two, not three) | 10 ms |
| 889bc2f61 | 82, 9, 8, 10, 10 ms | 11 ms |

Clock 0 up to the press on both, the place unchanged through ESC. Under the pause menu 531bb2809 packs the two runs, 889bc2f61 does not.

## Session 3

| Step | Result | What was seen |
|---|---|---|
| T-2652 7 | PASS | `localPosition` (-357, 0, 0) before, after a RESTART in the replay, WATCH pressed again and ESC, the title and a load, and after the next replay; -67.2 with the bar up |
| T-2652 9 | PASS at 1024x768 | (-133, 0, 0), up -72.19, away 0; dial clear of the bar; changed to 1920x1080 with the bar up: -67.2, out 0. Other sizes not played |
| T-2660 6 | PASS | WATCH while a timed run goes: white and running (1.74, 3.64); after it ABORTED, grey 3.35 |
| T-2256 1 | PASS | New run of 76.4 s with DISPLAY and WINDOW MODE under the cursor |
| T-2256 3 | PASS | Own book not opened since the load, then opened on STORAGE: the same picture at all 24 moments of the book and menus |
| T-2256 4, DISPLAY | PASS | Rows and values as live |
| **T-2256 2, a link under the cursor** | **a blemish** | The game draws a white outline round the link; the replay whitens the whole link (`link-live.jpg`, `link-replay.jpg`). On FURNITURE's page the WOOD BENCH is tinted in the replay, not live. The tabs' outline is right. Not compared with v0.24.528's replay |

No exception and no error of ours in session 3's log (sound events at the title and SteamAPI, Steam closed).

```
Replay options rows: the run recorded 592 mark(s) of ours in 89 change(s).
Replay book: copy made, 1035 renderer(s), 522 text(s), 15 change(s) recorded, 140 part(s) placed, 78 lit.
```

## Costs, v0.24.528 ONLY (889bc2f61), windows of 4 s from zero

| Part | Mean ms | Worst ms |
|---|---|---|
| Recorder, standing (`RunRecorder.SampleActors`) | 0.022 | 0.18 to 0.22 |
| Recorder, book open, cursor moving | 0.052 to 0.057 | 0.50 to 0.64 |
| Recorder, DISPLAY / GAMEPLAY open | 0.024 to 0.028 | 0.23 to 0.34 |
| Replay, `PracticeRunModule.TickReplayCamera` | 0.60 to 0.61 | 0.72 to 0.83 |
| Replay, `PracticeRunModule.DrawScreen` | 0.216 to 0.218 | 0.34 to 0.47 |

Run file 38,525 bytes for 114.7 s. So the worst with the book open is over 0.5 ms on v0.24.528 already.

## Left (my session reached its context cap)

1. **The same costs on 531bb2809:** `cost.txt`, then `costrep.txt` (T-2256 step 9, T-2325 step 5).
2. T-2325 step 1: `body.txt` (parts `body` and `bag`, filmed).
3. T-2256 step 7 (own menu and book in and after a replay), the tabs at 1x, step 8 (the old run).
4. The coordinator's four questions on the felled trees. Known so far: the second stump hangs under the tree's own `..._StumpLod(Clone)`; the half-cut model stays.

Everything is in C:/ForestCopies/t106: `h` (helpers; `start.sh`, `do.sh N < file`, `swap.sh old|new`), `old` and `new` (both builds' files), `oldrun` (a v0.24.528 book and options run of 76 s and its spot; its start state is not kept). After an `a1.txt` put the mouse sensitivities back (0.0721, 0.0658).
A copy of the settings must be made anew (mine is deleted): `prep.py` writes the test settings, `restore.py go` needs `start/config`, `start/plugins`, `start/patchers` copied first.

## The PC afterwards

Config byte-equal to the start (117 files), v0.24.528's released files and updater back, saves equal, my slot 1 taken out, `runner.txt` lists the live site's line only, game closed, locks free, Steam started through explorer.exe. Nothing went to speedrun.com or the live site.

    window size: the author's window size is kept: 2560x1664
    window size: the author's window size is 2560x1664, as it was

Read once more with winsize.ps1: 2560, 1664, not full screen.
