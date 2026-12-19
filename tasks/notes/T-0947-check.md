# T-0947 (PR 82) in-game check, 2026-12-19 (forest-tester, PC)

T-0947 is filed on PR 82's branch only, so its evidence lives here until the
merge thread records it (`tasks.py evidence T-0947 ...` after the merge):

In game, Dev build (PR 81+82 merged on main af1676c5), bridge 2026-12-19: log
'New game start: ... patched, mouse look held under the cover.'; Mouse X
injected at 3/frame for 10 s from the restart through the cover: camera yaw at
control 290.18 (site 4, player (891.73,100.12,349.77)); injection continuing
after control turns the view (look free), Vertical axis moved the player 12 m,
book opened, plane axe in hand (shot t0947-book, t0946-hud-c). Baseline
without the patch not run.

confirmed.md line for the merge: "Mouse look held under the new-game start's
cover (T-0947) and ClockText per-thread buffer (T-0946), Dev build of PRs
81+82 on v0.24.480, bridge 2026-12-19: Mouse X injected through the cover, yaw
290.18 at control (site 4), look / move / book free after control; run clock
and last-time read normally."

e2e full suite on that build: 5/7 pass. runmode fails "no Run mode attempt"
(practice file loaded; known, confirmed.md v0.24.466 note). restores fails
"no bush within 6 m of (428, 78, -4)" (= T-0555, open; not near these PRs).
