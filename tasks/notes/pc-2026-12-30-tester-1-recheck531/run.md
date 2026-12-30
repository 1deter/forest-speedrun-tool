# The recheck of v0.24.531's second freeze. "tester-1", 2026-12-30, 15:21 to 15:47 UTC

Dev build of b0503be66 (it calls itself v0.24.530), main install, no other game open, Steam closed for it, test settings in first, slot 1 of saves folder 0
(a copy of its slot 5), ANONYMOUS seen before the load. One start, one Full load. Everything asked for passes.

| Step | Result |
|---|---|
| 1. Start, Quick load | **PASS.** No exception, no new error. First Quick load 225 ms in place, the next five 163 to 168 |
| 2. T-2261 step 4, before any Full load | **PASS.** `berry-bush-run-replay.jpg`, four pairs (run, replay): whole, one taken, two taken, once more. The mouth of each taken berry is gone in the replay as in the run; the middle one still stands until it is taken. The known older fault is there: the mouths of berries not taken yet (left) or never taken (right) are missing in the replay from the start |
| 3. T-2803 step 1 | **PASS.** Photo owned, Full load, 57 s above the photo: the count stands at 7. Quick load: no `taken since the capture stay away` line, only `8 not at this capture stay away`. Run of 22 s over the photo's place with two berries taken: `the run changed 3 pickup(s)`: the two, and by the counts one more thing cleared on the way (item 197 was in an earlier look) |
| T-2803 step 2 | **PASS.** See the times below |
| T-2803 step 3 | **PASS.** A berry taken after the state: back after each of 10 Quick loads (states e, f, g, h, k of `tools/`); the one taken before the state stays gone. A placed hairspray: taken and back twice, taken again; taken before the state it stays gone, and the older state has it (`taken-back.jpg`). The bag was full of sticks (20) in all of it |
| T-2803 step 4 | not played, no such state at hand |
| T-2803 step 5 | **PASS.** `not hung anew`: 0 in the whole start. 16 door weights with their rock, 1 with its skull, 9 empty: the same after three Quick loads and after a WATCH with ESC. Weapon rack with two spears: one copy each, four times read |

## Times (in place, and the whole Quick load by the bridge's `done in`)

| When | In place, ms | Whole, s |
|---|---|---|
| before the Full load | 164 168 164 163 167 | 0.45 (one read) |
| right after it, a state made after it | 187 191 190 198 191 | 0.48 0.48 0.47 0.48 0.48 |
| about 10 minutes later, the same state | 163 163 164 163 165 | 0.45 five times |

`PickupKeeper.TakenList.Count` after the Full load: 6, and 6 again 10 s later; later 15 and 15.
**It rose once, and that is not the fault:** by the door weights in the cave it went from 15 to 54. Read entry by entry: 54 entries at 53 places, the photo in it once (hidden,
`Used` True), and it stood at 54 8 s later. Things there that the player owns already, each once. The next Quick load had 15 again, 0.44 to 0.48 s.

## Said for completeness

- My own mistake, no finding: a second state under a name in use is saved as `<name>-2`; I restored the first and missed a berry that was never in it.
- `Could not find icon for "Axe Plane"` once: from my try to hang the axe by hand on the rack while it was held.
- `taken since the capture stay away, not in its list` in the whole start: 13 times 1 pickup (197 at (354.3, 65.5, 1041.7) or 262 at (863.5, 127.0, -842.5)), 2 times 40, after the visit to the door weights. Never hundreds, never the photo named.
- I-1627 (a rock off a door weight) not answered: this save's rocks there gave no Take from any side.
- `Rack copies: N thing(s) the state doesn't hold, or holds once, taken off racks after the load.` came with every Quick load, N 1, or 3 with my spears.

```
Replay world: the run changed 3 pickup(s), 0 bush(es), 0 tree(s); 1 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall. Not here yet: pickup 112 at (828.1, 97.7, -706.6), pickup 112 at (828.1, 97.7, -706.6)
Replay prompts: 5 recorded, 6 kind(s) of icon to copy (LabelActionBig text, LabelAction text, SpriteActionBig, SpriteAction, LabelActionAltBig text, LabelActionAlt text).
window size: the author's window size is kept: 2560x1664
window size: the author's window size is 2560x1664, as it was
```

## The PC put back

Config, plugins, updater equal to the files found (117, 4, 1); my Slot1 removed, the saves equal; Steam started again through explorer.exe; locks free; game-copy off. Nothing was sent.
