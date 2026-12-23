# Timing runs from YouTube videos (T-1279, experiment)

Not part of the site. The author decides after seeing the numbers.

- **Fetching on the server: no.** YouTube answered the cloud container with
  "Sign in to confirm you're not a bot" (2026-12-22), and that is not worked
  around. So the frames are read in the viewer's browser: the page asks to
  share its own tab and reads the embedded player's pixels (author, 2026-12-22).
- `browser/read-tab.js`: the reader and the frame rate by stepping.
  `browser/test.js`: on clips whose frames carry their number.
- `browser/kit.js`: the measuring run on real videos, on a PC with Edge.
  `--self` checks the kit itself with a local stand-in player.
- `sync/pair-sync.js`: two players kept together by waiting, never by
  seeking. `sync/sim.js`: it against today's `/compare` on simulated players.
- `truth.json`: 163 verified runs whose moderators wrote the start and end
  down (speedrun.com's run comments, read 2026-12-22). 5 do not add up to the
  run's own time (`pG3yXwwDkqg`, `qo6Kftdwk4s`, `vuzB3uZUIsY`, `nYA2ws8A_3c`,
  `y1I80FpSM1w`): not used.

Tab sharing needs Chromium (Chrome, Edge); Firefox and phones cannot share
their own tab.

**Parked until after 1.0** (author, 2026-12-23). Never run on a real YouTube
video; no start / end / load / split detection written yet. The next step is
in task T-1279. `kit.js` and `sim.js` load the player class out of
`compare.js` as it was on 2026-12-22: after the COMPARE rebuild (T-1320), run
`node kit.js <out> --self` first.
