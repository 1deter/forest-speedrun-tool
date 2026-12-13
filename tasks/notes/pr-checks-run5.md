# Run 5 (branch claude/project-thread-hahwkp): tester steps

Six tasks, all checker-accepted (2026-12-13). Install a Dev build of this
branch (`deploy.ps1`, both files) unless a step says the run file alone.
Back up the save slot first; uploads off unless a step needs the local site.

## T-0701 (site) - a plain spot read carries the start save
Already proved by the site tests; the live repeat of run 4's FAIL:
1. Local site, a run-spot category with a published `starthash`, finish one
   official run on it with the run file alone (a new route, end = the
   category's end, no state kept).
2. `curl http://127.0.0.1:<port>/api/spots/<id>/foseg` (no `?state`): the
   reply has a `[startstate]` section whose `resume` hashes to the starthash
   (it had none before).

## T-0702 (plugin) - problem reports make no idle garbage
1. `[Diagnostics] MeasureModules = true`; put a few held reports in the
   problems held folder (or keep the ones the test install has; note how many).
2. Load Slot 1, stand still, window closed, 3 Perf (30 s) lines.
   PASS: `problems` is no longer in `most:` (or under ~5 KB/s; it was
   ~162 KB/s). Note the overlay total too (I-0067 asks for the rest).
3. Runs tab: the held-report offer still lists the same reports.
   If `problems` still shows high: with sending on and a report pending,
   TickSend lists the pending folder every 5 s - say so in the result.

## T-0703 (plugin) - Practice Share and sending off
1. Sending off (Runs tab). Practice, an own timed spot with saved runs,
   Share: Upload this spot's saved runs -> "N saved runs of 'X' queued, but
   sending to the website is off (switch it on in the Runs tab)."
2. The website line under it ends with the same reason.
3. Pick a website (read-only) spot: a dim line "A website spot: only its
   owner can remove it from the website." and no greyed Delete button.
4. Own spot: Delete from the website still asks Sure? on the first click.

## T-0704 (plugin) - leftover lines
1. Practice file loaded, Runs tab: no "Run mode: off ..." line; the dim
   "Official runs start from the run tool..." line shows.
2. Run file alone: the "Run mode: off" line is there with its tooltip.
3. Deaths tab, Reload the save picked: the note reads "Reloading loads your
   save at once. Not permadeath ... or multiplayer."
4. Edit HUD > Panels: "Show load-removed time even when the run had no loads".

## T-0705 (plugin) - Updates tab
1. A Dev build newer than the latest stable, Updates tab: no Download
   button, Check again sits at the left; status says up to date.

## T-0706 (harness) - no game step (pytest covers it).
