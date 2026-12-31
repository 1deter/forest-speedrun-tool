# The game test for v0.24.540, on 891671f6f (code = fb55d398e). "tester-1", 2026-12-31, 12:48 to 13:10 UTC

Dev build, main install, slot 5 of folder 0, the slot list ANONYMOUS before both loads; reports, uploads and sends off, `RecordActors` on. Four starts of the game, 1920x1080. **Everything that decides passed.**

| Step | State |
|---|---|
| T-2841 step 8 | **PASS**, twice. X 0.0721 / Y 0.0658 (denis's own, the tick missing in the config) and, after a restart, X 0.0721 / Y 0.4147 with `SeparateMouseXY = false`: two rows, ticked, both values untouched at the title, on CONTROLS, after BACK and on a reopen that starts on CONTROLS |
| step 1 | **PASS** at the title and in the pause menu, and on a fresh start with the log's line `shows one MOUSE SENSITIVITY row`. Nothing of Y's row shows |
| step 5 | **PASS** at the title, the tick in the pause menu too. Real clicks and drags on Y, SMOOTHING, XINPUT and ALL DEVICES at their moved places; rows 44.3 lower, none overlapping, BACK free, also at 1366x768 with ALL DEVICES unticked |
| step 7 | **PASS** at both places: one row, Y = X at once, rows back at (0, -23, 0), the log names the old Y (41.5; 31.6) |
| T-2208, `7 --alone --only 1` | **PASS**, 7 of 7: longest part **4.3 ms** (`clothes and blood: the meshes' places`), 11 frames; longest frame after the finish 25 ms. Two short runs: 4.3 and 4.0 ms |
| the ghost in the next run | **PASS**, by hand in runs of their own (`ghost.jpg`, left): shirt, trousers, backpack |
| Start and loads | **PASS**: Quick loads 164 to 168 ms, 0.00 m off; Full load 10.1 s (3 s of it my wait), 0.00 m; RESTART, WATCH and the real ESC fine. No plugin error or exception |
| T-2183 step 6 (not deciding) | **PASS**, once each: WATCH asked 1.9 s after the finish, the recorded player dressed (middle); RESTART asked 1.6 s after another, the next ghost dressed (right) |

Of the rest of T-2841: step 2 **PASS** at the title (drag and a typed number: both follow). Step 4 **PASS** for Y's old bar place (a press there works the tick, Y does not move by itself). Step 6 in part: values and places kept over BACK, a tab switch and reopen.

`controls.jpg`: first start; second start / untick; third start, equal and off / tick; untick in the pause menu.

## To know

- **SEPARATE X AND Y is a little larger, bolder and whiter than the game's own row names** (left edge the same). A blemish.
- Arrow keys do nothing on this page, before and after the tick, as the measuring of the same day found. So step 3 is not shown. No gamepad.
- With ALL DEVICES unticked the device list stayed empty (no gamepad on the PC): whether a listed device keeps clear of BACK at 1366x768 is not seen.
- The pictures nearest to an open or a tab switch show no flash of the game's two rows; they are not frame by frame, so 2 to 4 draws could be missed.
- A page left on CONTROLS opened on CONTROLS at the title; in the pause menu the first open after the load came up on DISPLAY.
- Not played: steps 3, 9, 10, 11, a video for step 6, T-2177 step 4.
- Exit 1 of round 7 is only the known PROBLEM line about 1920x1080.

## The PC afterwards

v0.24.539's released files installed (sums equal), patchers and denis's config byte-equal to my start, saves 0 of 48 changed, window size 2560x1664. Sensitivity X 0.0721, Y 0.0658, smoothing 0, written back and read again; `SeparateMouseXY` missing in the config, as it was. Game closed, Steam runs and was not restarted, locks free, `game-copy.py off` run. No crash, nothing sent. Pictures and logs: `C:/ForestCopies/t141`; my copy of the config there is deleted.
