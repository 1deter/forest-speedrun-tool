# PR 87 in-game check, b897c6ae (Dev build, bridge, 2026-12-19)

Shots in BepInEx/config/ForestOverlay/bridge/ (p87-*.png). Method: window set with SetResolution fullscreen true then false (false alone is ignored; the window stays 2560x1664); corner pixels measured with a script (corner == both lines, outside == background).

T-0962 PASS at 1920x1080 and 1024x768 for: ESC BACK cap, ESC CLOSE cap, first-start box edge + ENTER cap (1920), Overlay features box + A / ENTER caps, Runs rules panel, START RUN (panels mode), search key caps / frame / MODE button.
FAIL (not a corner fault): first-start box at 1024x768 has no bottom line (sides stop at y=523, row 524 dark). Same on v0.24.481 (p87-base481-1024-firststart), so not new. But the box sits at x 412..951 on the PR vs 242..781 on 481 at 1024x768 (run file and practice file both): a shift against "pixel for pixel". Likely code: MainWindowModule.DrawSendQuestion (frame of the window rect) / BoxLines.Lit vs the IMGUI window's pixel rect.
Not checked: a not-valid warning panel; 1366x768; baseline side-by-side of GENERAL states; Runs-on / held reports states.
T-0963 PASS: practice 1920 KEYS and GENERAL one 1 px line, x=789, grey (37) = row lines, clipped with the scroll; 1024 one column, no line; run-file GENERAL one column.
e2e --smoke: 2/2 pass.
