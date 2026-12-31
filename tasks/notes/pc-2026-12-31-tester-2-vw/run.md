# Sessions V and W (first two): round 56 steps 5, 4l, 1f, 2; round 49 step 3. "tester-2", 2026-12-31, 08:40 to 08:50 UTC

Dev build of ec5075775 (it calls itself v0.24.536), test copy 2, slot 5, five starts in three commands, through `../pc-2026-12-31-tester-2-abc/tools/round-looked.py`: nothing loaded before the slot list was looked at, ANONYMOUS each time it asked (4). Reports, uploads and sends off, speedrun.com key and site token empty. Each step played once.

| Step | Result | What was seen |
|---|---|---|
| 56, 5: loads with no run open | **PASS** | the game's logo and LOADING, not one other lit pixel (`load-no-run.jpg`); the version line isn't there either, it belongs to the title. Three loads: no slow tick of the 100% list in the log, though its guide was read again in each |
| 56, 4l: the timer's looks | **PASS** | PANEL 70 % and COMPACT 40 % come back after another profile and after a new start; a Transparent profile opens as PANEL at 0 %, one log line; in a run no box behind the rows, only the yellow band of the current split (`timer-transparent.jpg`) |
| 56, 1f: the menu at 2560x1664 | **PASS** for six pages, RUN LINES measured now; **1 FAIL, 1fn UPDATES: the script's** | below |
| 56, 2: the notices | **PASS** | 20 to 21 px behind the last letter of each, COMPARE TO too; WAITING FOR THE FIRST MOVE in white capitals with a yellow edge; long texts whole in 4 and 5 lines; a stack of three, a fourth sends a plain one away (`notices.jpg`) |
| 49, 3: the menu against the mocks at 1080p | **PASS** for six pages, the BACK and page row FAILs of 26 December are gone; **1 FAIL, 3n UPDATES, Tool row** | below; the cap's edge at the foot is one even line |

## UPDATES (`updates-1080-and-1664.jpg`)

Middle of each line in mock px, the foot measured from the bottom:

| | mock (up to date) | 1920x1080 | 2560x1664 |
|---|---|---|---|
| title | 55.5 | 56.0 | 56.0 |
| tab row | 112.5 | 114.1 | 114.1 |
| version, the first row | 221.0 | 223.0 | 222.9 |
| CHECK FOR UPDATES | 224.5 | 223.0 | 268.8 |
| Tool | 288.0 | 308.4 | 354.1 |
| BACK | 1021.5 | 1022.0 | 1022.0 |

- **Tool, 20 lower at 1080p:** the page says NOT CHECKED, "Startup check is off" (the copy checks nothing), a line that the up-to-date mock doesn't have. The mock of that state, `updates-err`, has Tool at 320.0: there the game's row is 11.6 higher, its grey line takes less room than drawn. Small, in no task.
- **2560x1664:** the narrower column puts CHECK FOR UPDATES under the version; the code means that (`UpdateModule.DrawLeft`, "a narrow column"). The tab names are drawn smaller there, so UPDATES stands further left; its middle is right.

## Script faults, for the script's owner

- 56 `1f`, `updates-ok`: it expects 1080p's places times 1.54, which the wrapped line and the smaller tab names can't have at 16:10.
- 49 `3`, `updates-ok`: it is held against the up-to-date mock while a test copy always shows NOT CHECKED. `updates-err` is the mock of that state.
- Both rounds end with the known PROBLEM line about 1920x1080 (the app's own copy of the registry); the real size was 2560x1664 before and after.

## Tasks

- **Closed: T-0839, T-1073, T-0761, T-0815, T-0881.** For the parts played earlier their evidence names the notes. T-0881 asks for title, tab row, page row, first row and BACK; the Tool row is none of them. The RUNS tab doesn't exist with the practice file and is not in that task's scope.
- **T-0779 open.** Its first line, title, code and timer staying over a load while an attempt is open, was seen by nobody that I could find: round 2 step 3l showed them gone, as a save loaded by hand turns run mode off. It needs a run with On death = Reload save, a death, and a picture of that load.
- **T-2206 open** (built): the strips are right. The log line that names the ghost's longest part needs a first long finish (`7 --alone --only 1`); no such line came here.

## The PC

Game closed by the rounds, all locks free, Steam running and never restarted. Window size 2560x1664. Saves: 48 files, all equal to the start by checksum, so nothing was put back. Copy 2's settings file is byte-equal to the start; it now holds the plugin files of ec5075775. No Windows question came.
