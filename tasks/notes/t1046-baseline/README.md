# T-1046 quick-load baseline, released v0.24.486 (Dev build of the tag), 2026-12-21

PC: EXPO off (since the 2026-12-16 BIOS reset), 2560x1664 borderless, vsync off, no frame cap. Slot 1,
Creative/Peaceful, god mode on (practice). Uploads off for the run (the author's install had SendRuns on and
the test bridge off: both switched for the test and put back after). Slot 1 equal to Slot1.deter-backup
before; never saved. Tools: `../t1046-tools/quick.py` (the build thread's, unchanged), `summarize.py`,
`frametable.py`, `pre.py` (bridge lines before a run).

Spots: **pgy-surface** - a test spot made for this at Slot 1's spawn (428, 78.48, -4), axe + lighter held at
the capture (`held = 80,48`, `streaming = unloaded`); file `segments/pgy.txt` +
`savestates/segments/pgy-surface.fosave` (removed after the tests). **andromeda bridge**
(s-f2b06927450b, the author's) - a cave spot, lighter only at its capture.

## Step 1 - IL: `T-1046-il.txt` (50 bodies).

## Steps 2 / 3 - frames after a restart (`frames-*.txt`, table `frames-table.txt`; >= 10 ms frames, offset in frames)
Surface ~437 fps, cave ~328 fps. Restore line: "done in 135-144 ms ... streaming force-unloaded".

| Spot | +2 | ~+85..90 | ~+250..280 | later | settles |
|---|---|---|---|---|---|
| surface x5 | 66-70 ms | 112-114 + 161-182 ms (+25-42 around) | 70-75 ms | 35 (+125), 25 (+480), 44 (+660), then 16-20 ms rarely | by ~+700 frames (~1.6 s) |
| cave x5 | 30-74 ms | 115 + 46-153 ms (run 1: 116/153/129 + a 52/84 tail to +385) | 76-81 ms | ~50 ms at +555; **then ~30 ms every ~350 frames (~1.1 s) for the whole 10 s** | **never in 10 s** |

So: three big frames on both (+2, +85-90 pair, +250-280), all within ~0.7 s; the cave adds a periodic
~30 ms hitch that does not stop (the note-8 "continuous" hitches; its cause not named here).

## Step 4 - hands (`hands-*.txt`; HeldIds polled every 0.1 s after the restart command returned)
| Case | restart command | hands | log |
|---|---|---|---|
| same items held (axe + lighter) x3 | 0.53-0.57 s | 80,48 throughout | "hands kept as captured (the game's re-equip skipped)" |
| axe put away before (n 1) x3 | 1.06-1.07 s | **empty, back 80,48 at +1.18-1.29 s** | "hands put away in ~440 ms", "re-equipped by the game" |
| stick out instead (n 1) x3 | 1.03-1.06 s | **empty, back 80,48 at +1.29-1.32 s** | same |
| twice, 0.8 s apart x3 | 0.52-0.56 s each | 80,48 throughout | held both times |

So when the hands differ from the capture, ~0.45 s goes on putting them away inside the restart, then they
stay empty ~1.2-1.3 s more (the game's own re-equip after its 1.5 s wait): ~2.3 s from F7 to items in hand.
Visual (`shots/stick-restart-sheet.jpg`, a shot costs ~1 s so the spacing is ~1.5 s): empty hands at once,
axe drawn next, lighter last; settled by the 4th shot. No juggle seen in the "twice" case.

## Not done (stopped at the context cap): steps 5 (streaming kept) and 6 (CoopTreeId count).
