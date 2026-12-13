# In-game checks for the watermark thread (branch claude/project-thread-72dcfg)

## T-0709 - the HUD's top-left title line: FOREST OVERLAY, fixed look

Checker: accepted on the third review (commit d349982b). Needs: a Dev
build of the branch (bridge), any save in the world. No uploads involved.

Steps (screenshot each, at 1920x1080 unless named):
1. Top left: `FOREST OVERLAY` white, `V0.24.n` grey beside it on one
   baseline. Same size as the F2 menu's title row (open F2 and compare:
   21 px / 18 px font at 1080p). The black stroke is solid all round with
   no smear or broken edges; the version reads easily over sky, snow and
   a dark cave.
2. Settings > HUD text size: step it through every size (10 ... largest):
   the title line does not change size; the other HUD lines do. At size
   10 the Edit HUD outline still contains the whole title and the grip
   does not sit on it.
3. Switch the UI palette / theme: the title line does not change colour.
4. Resolutions 1280x720, 1366x768, 2560x1440 (`Screen.SetResolution`):
   at each the line is crisp (ring 1 px at 720 / 768, 2 px at 1080 and
   1440), sized as the F2 menu's title at that resolution.
5. Names: F2 menu title row reads `FOREST OVERLAY  V...`; the title
   screen's version line beside BUILD ID reads `FOREST OVERLAY V0.24.n`
   and is not shrunk or overlapping; the key list names F2 `Open Forest
   Overlay`; the pause menu entry under OPTIONS still says `OVERLAY`.
6. Known edge (not a fault of this task): a title line taken out of the
   column in Edit HUD draws as an ordinary HUD value ("Forest Overlay
   v..."), which still follows text size and palette. Note what it looks
   like; the author decides if it should get the fixed look too.

Related: T-0522 (other HUD lines' smeared halo at low resolutions) is not
changed here; the same whole-pixel ring could fix it later.
