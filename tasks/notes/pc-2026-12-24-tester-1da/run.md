# PC tester "tester-1", 2026-12-24 from 07:56 UTC: v0.24.504's gates, first half (stopped at the 250k context cap)

Main install, Dev build of f3e457d8e (calls itself v0.24.503), started from the exe (folder 0, borrowed Slot 1), 1920x1080, god mode, enemies off.
Sends off, key and token empty, site address dead.

## T-2095 item 3 and the WATCH part of 4: T-2230 PASS
| Step | Result |
|---|---|
| 1, 2 | PASS 8 of 8 (0.2 0.6 1.0 1.6 2.2 3.0 s after going in, 0.8 2.0 s after coming out): at the spot from the first reading, `in caves False`, speed 0, axe in hand, walks; no `let go` after the restore |
| 3 | PASS (0.6, 2.0 s): at the spot, in caves, walls there |
| 4, 10 | PASS, in and out by hand, axe back; the let-go line also with a timed spot armed |
| 5, 6 | PASS: RESTART 0.6 / 2.0 s, Go, `tp`, Keep loaded with its log line. The axe is back after each |
| 7 | PASS: in and out, 0.6 / 2.0 s, start state 1600 m away, so the cave unloads. After Cave 5 on foot and Go to Cave 1: `in a cave`, not cave05. Left by the camera's own toggle; **a real ESC was not pressed** |
| 8 | PASS: in 0.6 / 2.0 s, out 0.6 s |
| 9 | PASS at the sea entrance (1263.2, 3.4, 1543.4), looking down; Quick load 1.0 / 3.5 s, `smoothLock` and `ignoreOceanTriggers` False after; swum in whole by hand |
| 11 | PASS: axe back; hands empty at Take stay empty |
| 12 | PASS: `a run is going, finish or abort it first`; with the freecam `switch the freecam off first`; the walk goes on |
| 13 | PASS at Cave 2's door (-314.3, 47.5, 941.0): in caves True before and after |

No exception in the log. Item 2, in part: `Replay actors: reading fire - cannibals:True animals:True`; none of the four bad lines.

### Seen on the way (not run on an older build, no id used)
- A state captured 5.5 s after Take, just after the let-go, restores 2.5 m below the cave floor (y 65.6, not 67.9), hands empty; a `tp` outside after it lands under the ground. One captured at 6.5 s is right.
- After a bridge `tp` (not Go) from Cave 5 to Cave 1, WATCH in Cave 1's door says `in cave05`.
- After swimming in by hand, Go to a spot on land without a start state leaves the rebreather's mouthpiece in view.

## T-2095 item 8: T-2197 begun (`t97a.py`)
- 1 PASS in part: `savespot`, `edit Type one`, `edit` alone open the right spot on LOCAL, EDIT, its row in view. **Left: letters in Find before, ONLINE open before, group folded, DELETE's box open.**
- 2 PASS in part: renamed, same name refused. **Left: after a game restart, a full run not offered.**
- 3 in part: `Type two (copy)` made. **Open: F7 straight after it left no `Restart` line in the log. Not known whether the key arrived or an untimed spot logs none. Look at this first.**

## NOT done
- T-2230 7: one real ESC. T-2197 the lines above and 4 to 6. T-2194 1 to 3, 8 (run file alone). T-2195 1 to 3, 9; 4 to 6 on a local site only. T-2196 1, 3, 4, 5, 7. T-2198 1 to 4; 5 on a local site only.
- `e2e.py` whole; `launch` and `runmode` with the run file alone.
- Item 12, ALONE, after the coordinator's word.

## A slip
`t97a.py` sent real keys (08:2x UTC, about 40 s) **without the `alone` lock**: the take was refused because tester-2 held `game-2` (since 08:18:11), and my command ran on regardless. The keys went only to my own window (the focus guard),
but it took the PC's focus. Any timing or real input of tester-2's in that time needs another look. Next time chain with `&&`: `loop.py lock take alone --by NAME --wait 600 && python ...`.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\672709068269\scratchpad\r`: copy it without `bak`, replace `672709068269` and `jovial-shaw-50e7e6` in `t/tools`, `mp`, `q8`, `restore.py`; take your own `bak`.
  `t\dll\f504` = the Dev build, `t\dll\r504` = the Release build of f3e457d8e. `k504` = my spots, states and runs (`q3surf`, `q3cave2`, `zz*`): copy into `config\ForestOverlay`.
- In a new worktree build `scripts/build-mcp.py`, `tools/BridgeMcp -o tools/BridgeMcp/bin/cli`, `site/ForestSite`.
- In `t/tools`: borrowed `slot1-out` as `0\SinglePlayer\Slot1`, `tc.sh [site address]`, `spots0.py`, `go2.sh f504 false` (now looks only at the main install's game). Local site: `lsite.py <checkout> 5085`, `gw.py`, `tc.sh http://127.0.0.1:5084`.
- `k.py`: `cmd("line", "picture", twice=True)` types into the command line with real keys, `said(p)` prints its log lines, `sheet("A")` joins the pictures. Mouse look by bridge: `axis "Mouse X" 3 0.2`.
- `s7.py zza:in:0.6:2.8`: WATCH in a door's walk.

## End
Game closed, my locks and local site freed. v0.24.503's release files, config, patchers, `steam_appid.txt`, saves and runner.txt equal to the start, borrowed save out, window 2560x1664 in the real registry, Steam left running. Nothing sent. No new ids used.
