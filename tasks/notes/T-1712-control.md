# T-1712 Does a cave entry's freeze change when the player can move again?

For denis and the speedrun.com moderators. v0.24.502 Dev build or later, alone on the PC, `tp` / `foot.py` as in T-1713.md.

**Measured 2026-12-24**: the table is in docs/decisions.md (*A cave entry's 0.4 s clean-up freeze*), every row in
`tasks/notes/pc-2026-12-24-tester-1da/run.md` (claude/project-thread-nobl9b, c49244992) and `...-1cy/run.md` (state 2, claude/project-thread-0o4mzu).
What the code said held: only a new game with no save loaded differs, 0.03 s as shipped, 0.06 s with no clean-up. Step 4 was
left out: the tester found no cave door that is walked through.

## From the code and earlier reads (not measured for this question)

- `MergeAssetUnloads` (T-1713, T-2090) works in official runs too: nothing in it asks for run mode, and the run file has it on.
- The run timer adds up real time (`Time.unscaledDeltaTime`), freezes included. The entry animation and the game's waits run
  on game time. Nothing in the game waits for the clean-up itself (T-0950).
- How much of a freeze the animation makes up is `Time.maximumDeltaTime` (game-notes: *not one value in this game*):
  - **9** once the process has loaded any save: the animation moves on by the whole freeze. The end stays where it was, unless
    the freeze itself lasts past it; then the player gets control when the freeze ends.
  - **0.3333** in a new game of a process that never loaded a save: each freeze moves the animation by 0.333 s at most, the rest
    is added to the entry. Expected: 0.37 s = about 0.04 s later, two of them 0.07 s, a freeze of 2 s about 1.7 s later.
- So one freeze instead of two can give control back EARLIER: about 0.04 s in the second case, a whole freeze when memory has
  leaked. In the first case it changes something only when the freezes outlast the animation. T-2090 also moves the one left up
  to 0.1 s of game time later, which counts only if it then lasts past the animation's end.
- A mouth that is walked through has no animation: a freeze there always falls into time the player could move.

## Settings

| | `[Performance] MergeAssetUnloads` | `[Performance] CaveEntrySkipSweep` (Dev) |
|---|---|---|
| G, the game's own | false | false |
| M, as shipped | true | false |
| S, no clean-up | true | true |

| State | How | `maximumDeltaTime` |
|---|---|---|
| 1 new game | game started fresh, New Game, NO save and no savestate loaded before; `tp` to the door | must read 0.3333 |
| 2 save | game started fresh, a save loaded once | must read 9 |
| 3 leaked | as 2 with `[Fixes]` `PruneDeadSubscribersOnLoad`, `StopLeakedThreadsOnLoad`, `ClearPathPoolOnLoad` all false, then full loads from in game, never over the title, until a G entry's freeze is 1.5 s or more (or 15 loads) | 9 |

Put the three `[Fixes]` back to true after. If 15 loads do not make the freeze longer, say so: then the leak denis means is another one.

## Steps

1. A logger that writes, every frame from the *Take* press for 12 s: `Time.realtimeSinceStartup`, `Time.time`, `Time.unscaledDeltaTime`,
   `FpCharacter.Locked`, `MovementLocked`, `enabled`, the body's `isKinematic`, the position, and the run timer's `Elapsed` if a
   run is going (arm a spot that starts before the door). Keep it in memory and write it out after the 12 s.
2. Find once which of these ends the entry: hold forward from the press on, and note the first frame in which the player moves by
   the key. **Control back** = that frame, in every row the same way.
3. Cave 5 door on foot, states 1, 2, 3 with G, M, S: 5 entries each, G / M / S in turn. One row an entry: state, setting, real time
   from *Take* to control back, the run timer's over the same frames, game time over them, each frame of 50 ms or more (its length
   and where it began), private MB.
4. State 2 and 3, G / M / S, 3 times each: a mouth walked through without *Take*, forward held by the clock. Real time from the cave state
   (`IsInCaves`) to a fixed place about 10 m in. No such mouth found: say so and leave it out.

## Read it like this

- Median and range of "control back" for each state and setting, and the difference to G. Frames are 3 to 4 ms: call a
  difference real only when the ranges do not overlap.
- The question for the moderators: how far M and S are from G in states 1, 2 and 3.
