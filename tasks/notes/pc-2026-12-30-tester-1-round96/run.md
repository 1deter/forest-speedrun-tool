# Round 96, round 7 2b, the window size. "tester-1", 2026-12-30, from 03:33 UTC

Dev build of 36398a180, main install. No release, no tag.

## 1. The window size before anything was started, 03:35:17 UTC, the real registry (WMI, `tools/winsize.ps1`)

Width 1920, Height 1080, "Is Fullscreen mode" 0. The game had not been started by this session. (tester-2's copy of the game was running then: both installs share this key.)

## 4. Line 2d: the lines of the last session's round 7 step 2 (f576bb532, its log was kept)

`round7-step2-finish-lines.txt`, whole. The finish frame itself was 24.1 ms. The 35 and 39 ms frames are 155866 and 156565, about 7100 and 7750 frames after the finish: 2d's 39 ms is not the finish frame.
