# PR 95 (T-1010, head eb0e8200) in-game check, 2026-12-20

Dev run file alone (-NoPractice, Profile = Practice), Slot 1, Dev build v0.24.482 (same version string as the shipped one). Shots in the install's BepInEx/config/ForestOverlay/bridge/ (pr95-NN-*.png).

- 1 PASS: GENERAL has SPEEDRUN.COM under SENDS TO THE WEBSITE, Key row GET KEY / PASTE, Finished runs grey; RUNNER has only Name (pr95-02-general). Not compared against the mock pixel for pixel.
- 2 PARTIAL: PASTE of non-key text: NOT A SPEEDRUN.COM KEY in red (pr95-03). Real-key path (CHECKING -> SAVED, name in RUNNER) NOT CHECKED. A key-shaped fake pasted: "SrcSend: the key was not saved - speedrun.com does not know it" (the key row kept the red NOT A SPEEDRUN.COM KEY, pr95-05; the same label for a refused key as for non-key text - ux nit). GET KEY not clicked (would open a browser). Live site answered `HTTP 404 no such endpoint` to the account link (the new endpoint is not deployed): "SrcSend: account not linked on the website".
- 3 PASS (forced): attempt of e2e-new-game (src 02q88072/5q84dgkl) finished with FinishRun over the bridge; the run is NOT VALID (test bridge), so Reasons was cleared by hand to reach the state. Finish panel: F3 HIDE, F8 SEND TO SRC at the right (pr95-07). F4 VIEW ON THE WEBSITE was absent (uploads off, attempt not sent), so the 34 px spacing after it was not seen.
- 4 PASS except ENTER: F8 pauses (timeScale 0), box over the shaded game (pr95-08); CTRL V with text: NOT A LINK (pr95-09); CTRL V youtu.be link: link + yellow SEND (pr95-10); ESC closes box, timeScale 1, window closed (pr95-11). ENTER-does-nothing NOT DONE: the permission layer refused the ENTER keypress in the send box (no link then, so nothing would send).
- 5 NOT REACHABLE: the Runs tab DETER list needs uploads on and shows only runs sent to the website; the test run was bridge-flagged and unsent (pr95-12).
- 6 NOT DONE (by the brief).
- 7 PASS: with a fake key in the cfg (SpeedrunKey, no validation on load: SAVED + x, Finished runs ticked, pr95-15) the x gives PASTE back + Finished runs grey (pr95-16) and the finish panel loses SEND TO SRC (pr95-17). Log: "SrcSend: key removed from this PC".
- 8 PASS: 1024x768 box (pr95-13) and Settings band (pr95-15) fit.
- Key never in the log (0 matches) or the cfg after the x. Problem-report `SpeedrunKey = <removed>` NOT CHECKED live (unit tests only).
- e2e launch + tabs: FAIL at "savestates idle" - the run file alone has no savestates (environment, not the PR); tabs did not run.
- Observation: the finish panel still shows NOT VALID after Reasons was cleared (stale text; forced state only).
- No attempt reached the site (uploads off: "not sent - sending attempts is off"); nothing to delete.
