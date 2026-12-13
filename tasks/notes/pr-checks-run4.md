# In-game checks for cloud run 4 (branch claude/project-thread-2c6but)

## T-0638 - PLAY on a run-spot category with the run file alone

Checker: accepted on re-check 2 (commit 889182ae). Needs: the run file
alone, Dev build (bridge), a local PR site (uploads off the live site, rule 13).

Set-up on the local site:
1. A published run spot with a game-save start state on the site (a spot
   shared from the practice file whose start state is a preset made with
   `BridgePresetFromSlot`; `GET /api/spots/<id>/foseg` must show a
   `[state]` section whose `resume` line is set).
2. A category PUT with `spot = <that id>` and `starthash = <SHA-256 of the
   save>` (the hash is the spot's start-state hash; `start` not newgame).
3. Point `[Site] Url` at the local site; remove the practice file.

Steps:
1. Runs tab: the category is not grey; its page shows PLAY.
2. PLAY: log `Run mode: run spot start (PLAY... ) ...; reading the spot from
   the site.`, then the run start's `loading through the game's own load`,
   `the clock starts on the spot's start (...)`, `attempt 1 started (... from
   '<name>' (community spot <id>, start state <hash>, a preset save)`.
   `config/ForestOverlay/run-starts/<id>.foseg` exists.
3. Move: the clock starts; reach the category's end: the attempt finishes.
4. PLAY again (or F7) during an attempt: a reset, log `... from the copy
   read this session.` and no request.
5. Bridge: `newrun <category>` starts the same way; `newrun <category>
   Normal` is refused (no difficulty for a run-spot category).
6. Wrong hash: edit the category's `starthash` to another 64-hex value,
   restart the game, PLAY: notice "Run not started - the site's game save
   for this category is not its official one (...)", no load.
7. The site judges the attempt: the spot line green (no "another start
   state" finding).
