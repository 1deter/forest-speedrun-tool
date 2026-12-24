# PC tester "tester-1", 2026-12-24 15:27 to 15:52 UTC: v0.24.506's smoke done, v0.24.507 gates 1 and 2; ended at the context cap

Main install, exe start, saves folder 0 (title list ANONYMOUS), borrowed save in Slot 1, 1920x1080, local site on 5085.

| What | State |
|---|---|
| T-2102, v0.24.506: `e2e.py --smoke`, the tag's Dev build | **PASS** 2/2 |
| T-2102: release files, spot 1.342 s (real W), WATCH (F9) to the end, real ESC | **PASS**, back at the same place and panel, no exception |
| v0.24.507 (238d8071e, Dev build) gate 1: `e2e.py` whole | **PASS** 7/7 |
| gate 1: `launch` + `runmode`, run file alone | **PASS** 2/2 |
| gate 2, log of the first start | **PASS** ("20 kinds" line; no `_scaleDepth...`, no `Replay marks: ... not kept`) |
| T-2329 step 1 (gate 6) | **part**: `hit-by-enemy (regularMale)` and `(skinnyMale)` in the log. No mutant's hit yet; run file, WATCH and site page not looked at |
| Run P, gates 4 and 5 of P, the rest of 6, 7 (T-2254), 8 | **NOT DONE** |

Seen, not failures of a gate: the two known lines of gate 1 (Steamworks from an exe start; `Screen effects: not found` on the way to the title, run file alone).
Not looked into: one `NullReferenceException` in `PlayerInventory.AddItemNF` (a patched method) in the log of run P's session, while I spawned enemies and died; no cause known. Watch for it again.
`e2e.py` from this checkout twice said `game threw NullReferenceException` when it launched the game itself (the game did start). Launch it first with `m.py game {"action":"launch","via":"exe"}`, then it runs.

## Run P: a try, not usable
Recorded once (157.1 s, kept as `keep\zz-p`): a cannibal killed me in place of the fall, and I teleported out of Cave 2 afterwards. Record it anew. What I learned:
- denis's config has `[Deaths] GodMode = true`: it is set each frame, so `Cheats.GodMode false` does not hold. `p507.py`'s `god(False)` turns the setting off.
- The first death counts once a loaded world: `rl.py` goes to the title and loads slot 1 again (18 s), loads the probe and turns god mode off.
- A spawned enemy comes about 3 s after the call and walks off. `Fp7.Bring <type> <m>` puts it beside the player; `Fp7.Near` lists type and distance.
- Health put back every 0.1 to 0.2 s is not always enough with several near. Clear the first ones before the next kind, and before the fall: `Clear` hits them with 9000, and one can still strike until it lies.
- `tp 650 190 -686` from a live, free player should give the fall; not proved.

Steps: `rl.py`; `p507.py setup start hits armsy clear fall fin`, each part its own call (a minute each at the most). Read `hit-by` in the log after each part.
For gate 5: `keep\newgame-...48.403.run` is the older official run (first death, then Cave 2). For T-2254: `keep\e2e-blueprints-131835`.

## Set up again
Scratchpad `C:\Users\<user>\AppData\Local\Temp\claude\s\400844941323\scratchpad`: `t\tools` (all scripts, already pointing here), `t\dll\dev507`, `t\dll\rel506`, `src507` (the commit's files, its site built), `fp4` (Fp7's project), `slot1-out`, `bak` (the PC as it was at 15:28, **v0.24.506's release files**), `restore.py go` (right for this `bak`).
1. `slot1-out` to `0\SinglePlayer\Slot1`; `python lsite.py <scratchpad>\src507 5085`; `bash tc.sh http://127.0.0.1:5085`; `python cfg.py set Runs.RecordActors=true`; `dev507\*.dll` into `plugins`; `bash launch.sh 1`.
2. For another checkout, put its name in place of `keen-visvesvaraya-173889` in `t\tools`, and build `scripts/build-mcp.py` there.

## End
Game closed, local site stopped, my locks free, tester-2's game untouched. v0.24.506's release files, config, patchers, `steam_appid.txt` and saves compared equal to the start; borrowed save out; the real registry reads 2560x1664; Steam running. Nothing sent to speedrun.com or the live site.
`runner.txt`: every line of the start is there; one more, for 127.0.0.1:5086, is not from my site (5085).
