# v0.24.533's gate, session 1. "tester-1", 2026-12-30, 20:33 to 21:20 UTC

Dev build of 8f9a9b15e (it calls itself v0.24.532), main install, Steam closed, slot list ANONYMOUS seen before each load, slot 1 of saves folder 0 (a copy of its slot 5).
For comparison v0.24.532's own Dev build (tag, 1674ca3fa, built from a plain copy of its source), same scripts. Whole output: `output.txt`; every asked-for log line whole: `lines-533.txt`, `lines-532.txt`.
**One deciding step fails, and v0.24.532 fails it the same way. No fault found that is new. Step 5 (the paused replay) NOT PLAYED: the session was over its context cap.**

| Step | Result |
|---|---|
| 1, start and loads | **PASS, with a question on load times** (below). No new kind of error or warning. ESC and WATCH played in the steps below |
| T-2264.1, Full load, three rounds of away, Quick load, back | **PASS**: 3, then 3, 3, 3; no removal line |
| T-2264.2, the same with a WATCH left at its start by real ESC | **PASS**: 3, 3, 3; no removal line. The run took two of the three berries: the third was not taken in five tries |
| T-2264.3, one berry taken, state made, Full load, Quick load | **PASS**: 2 and 2, and still 2 about 12 s later |
| **T-2264.3, the same with the liberty cap** | **FAIL, old**: Full load 0, **first Quick load 1** (wanted 0). Finding 1 |
| T-2263.1, take, away 8 s, RESTART | **PASS**: 1 at once, after 2 s and after 4 s; `TwinPickups:` line there |
| T-2263.2, twice more | **PASS on the count of mushrooms** (1 each time, goes with the real key each time). **The item's count did not rise**: finding 2 |
| T-2263.3, WATCH after that | **PASS**: seen before the take, not seen after it, seen on a jump back. Read by its renderer: the replay hides it, the object stays active, so a count of active `PickUp`s says 1, 1, 1 (that was my first reading; repeated, `r2`) |
| T-2263.4, Quick load at once without leaving | **PASS on the counts**: mushroom, stick and berry back, 1 / 1 / 3, twice each, can be taken again (stick 14 to 15). **Not as written**: the mushroom gave a `TwinPickups:` line both times, where none was expected; stick and berry gave none |
| T-2262.4, a new run that takes one berry, WATCH twice | **PASS**: 3, 2, 3, 2, the taken one gone; after ESC 3 |
| T-2808 (step 5) | **NOT PLAYED** |

## Findings

1. **A mushroom that was taken before a state was made is back after the first Quick load of that state.** Take the liberty cap, make a state there, Full load it: 0, also 12 s later. Quick load it: 1, a new clone, drawn, still there 11 s later. In a repeat (Full load, about 4 s, Quick load): 1 again, and a second Quick load straight after: 0, with `removed 1 that appeared late`. Four of four first Quick loads on this build (`p6` and `r1`, in two starts of the game), two of two on v0.24.532 with the same counts. By the note's own list ("taken and stands again where it should not") it is of the kind that holds the release; it is not made by it. Cause not looked into.
2. **Taking the liberty cap does not raise its count**: 7 before and after, of at most 10, on both builds; the log says `Pickup gone, inventory unchanged`. The key was held 1.2 s; presses of 0.08 to 0.25 s did nothing. Whether a held E eats it was not looked at.

## Load times, `in place: done in`, ms

| | this build, first game | v0.24.532 | this build, fresh start, same scripts as v0.24.532 |
|---|---|---|---|
| soon after the start | 173, 237, 169, 193; 204, 174 | 160, 219, 163, 160; 180, 165 | 168, 164, 168, 163; 183, 160 |
| at the end | **236, 235, 235, 233, 237, 235, 236, 248** (after 22 min, many loads and runs) | 186, 191, 167, 166, 169, 166, 166, 183 (after about 5 min) | 190, 167, 168, 168, 167, 166, 167, 194 (after about 5 min) |

Like for like there is no difference. **Open:** in the long game every Quick load took about 70 ms more, above the 215 asked for; v0.24.532 was not played that long, so whether it does the same is not known.

## For the next tester

- **Step 5's scripts are written, none has run:** `tools/u0` (helpers, the level meter beside other work), `u1` to `u3` (films: soda can and water; a burning axe and a bomb; an axe lit before the start), `v1`, `v2` (the shine; the end and ESC). Still to write: T-2808 session 2, steps 2 (held at the start, far jump, free camera), 3 and 4. `meter.ps1` is in `C:\ForestCopies\t118\h`. First `s2`, `p0`, then these, through `go.sh`.
- The film `u1` needs `picks` from `s2`. Nothing was listened to: nothing is known here about a torch or fuse heard on the way out.
- **Starting through explorer.exe with Steam closed listed an ACCOUNT's saves**, though `GetLocalSlotPath` named folder 0 and the script's own check passed. Nothing was loaded, the game was closed. All starts after it were the bridge's `via: exe`, as in the gates before, against the brief's "through explorer.exe": those say ANONYMOUS. Look at the list each time.
- I closed Steam within seconds of tester-2 starting their game (I had looked just before). They say it spoiled nothing.

`window size: the author's window size is kept: 2560x1664`
`window size: the author's window size is 2560x1664, put back; it was 1920x1080`

## The PC afterwards

v0.24.532's released files and updater, config (117 files) and saves (48) byte-equal to the start; my slot 1 gone; window 2560x1664; game closed, Steam process running (started through explorer.exe, sign-in not checked); locks free; `game-copy.py off` run. `runner.txt` lists the live site alone. Nothing sent to speedrun.com or the live site: sends were off and the site address a dead one. No firewall question seen, no answer from denis about one.
