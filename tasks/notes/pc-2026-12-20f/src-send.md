# PR 95 real speedrun.com send (T-1010 srcbox), 2026-12-20 ~12:55-13:00 UTC

The author asked for one real test send (they delete the run themselves).
- Dev build of PR 95 at 93dc507f, run file alone (deploy.ps1 -NoPractice). Key already saved (SAVED + x); Finished runs ticked by a real click (yry-general, yry-tick).
- `srcbox 02q88072/5q84dgkl 600 Normal`: box over the title, BRIDGE TEST / NORMAL / 10:00.000 / 2026-12-20 (yry-box).
- Paste: clipboard set to https://example.com/forest-overlay-bridge-test, the box's PasteLink called over the bridge (sendinput sends no Ctrl combos); log "SrcSend: CTRL V - the video link ..." (yry-pasted2).
- ENTER as a real key (sendinput 1C), once: "SrcSend: sent - speedrun.com run y616rqjm, awaiting verification."; box "Sent to speedrun.com  AWAITING VERIFICATION", ENTER OPEN ON SPEEDRUN.COM (yry-result2).
- speedrun.com API GET runs/y616rqjm: status new, PT10M, category 02q88072, video the placeholder, player user 8v6dqw2x. https://www.speedrun.com/the_forest/runs/y616rqjm . PASS.
- Clean-up: Finished runs unticked, key removed with the x (GET KEY / PASTE shown, yry-key-removed); cfg SpeedrunKey empty, SpeedrunSend false; the bridge- line removed from speedrun-sent.txt (header only); v0.24.484 Release pair deployed from the tag; game closed; lock released.
- The run stays on speedrun.com for the author to delete; the key should be regenerated.
