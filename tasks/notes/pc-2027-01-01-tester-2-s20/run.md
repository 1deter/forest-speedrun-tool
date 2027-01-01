# T-2879 and T-2881 for v0.24.553, then T-0774 and sitting 15: tester-2 (a fresh one), 2027-01-01

Dev build of 18ec1d4be: de95c540e with 83378eebe merged in (no code of its own; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS),
`alone`, the round's local site, sends off. Pieces in `tools/` (`do.sh <piece>`), everything printed in `output.txt`.
Clean start: no error or exception of the plugin in the log; three warnings, the known ones: HarmonyX's isBatchMode, SteamAPI_Init, FirstPersonCharacter not found yet.

## T-2879: PASS, steps 1 to 3 (`steps.jpg`)

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | 1920x1080, two steps: "Hold Left Alt to click" whole, a gap and the frame below it; steps, Done / Can't / Help, the box and Send whole. For its first seconds the notice "Live session open" lies over step 1; gone in the picture kept |
| 2 | PASS | The same session, the window changed to 1366x768, 1280x720, 1024x768 and 2560x1440: the same at each, the steps' lines too (the line's height measured anew: 23.1, 24.5, 23.1, 23) |
| 3 | PASS | A step of two lines at 1920x1080: both whole, the rest 16 pixels lower, the last line whole |
| 4 | not played | optional |

## T-2881: PASS, all four steps (`options.jpg`)

Fullbright on N, pause menu > OPTIONS > DISPLAY, 1920x1080, real mouse and keys.

| Step | Result | Seen |
|---|---|---|
| 1 | PASS | RESOLUTION's list opened by a click: N, then `/` stand in it (`N/`, NO MATCH), Fullbright stays off, no command line. ESC: the list shut, 1920x1080 kept, OPTIONS open |
| 2 | PASS | FIELD OF VIEW's number clicked: N, `/` stand in it in red, Fullbright stays off, no command line. ESC: 95 again, OPTIONS open. Once more with N and ENTER: 95, nothing of ours |
| 3 | PASS | List shut, no number open, on the same page: N switches Fullbright on, N again off |
| 4 | PASS | List open, F2: the list shuts and our window opens; F2 again: the OPTIONS page is back |
