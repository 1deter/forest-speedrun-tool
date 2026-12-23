# Bug hunt: what to check on the PC (T-1380 to T-1394)

From the commits' own PC check lines (`git show <hash>` has the scenario). Turn sending off
or use a test token before anything that finishes a run (router rule 13); back up the config
before the steps that change files. Where a step says a file is busy, hold it open from
PowerShell: `$f=[IO.File]::Open(path,'Open','Read','None')`, release with `$f.Close()`. Not read-only.

## T-1380 Hunt: 100% list and run-save runs judged or restarted wrongly

- `ad4e5cdc` **100%: an item in your hands at the end no longer counts as missing.** in any save hold the plane axe, open the 100% tab in a fresh launch: Plane axe is ticked. In a 100% attempt press the plane panel with the axe out: "Hundred percent:" in the log does not name the Plane axe.
- `3fc968ce` **100% tab: a new run no longer starts with the last run's items ticked.** pick up a listed item (the map), 100% tab ticks it. Quit to the title, New Game: the item is MISSING again. The same with F7 in a run.
- `3df7e71e` **Restart on death works in runs that start from a run save.** run file alone, a category with a run save, the setting on. Play, start the clock, die: no death screen, the log says "attempt 1 ended - death" and "restart on death", the save loads, attempt 2 is ready with the clock at 0. Then the same with a new-game category: as before. Setting off: the game's own death.
- `62b80b18` **A 100% run from a run save is no longer always "not 100%".** a test category with a run save and "Run must also show: the 100% list": finish it, the attempt's log has a `hundred` line right after the end event. A new-game 100% attempt: the line as before, once.

## T-1381 Hunt: runs, paint, pins and website spots lost on a busy or full disk; free timer drift

- `4a7365fc` **Free timer: a clock left running for hours no longer drifts from real time.** cap the game at 144 fps, start the free timer and a stopwatch together, compare them after 90 minutes; they agree.
- `63d7f77d` **One damaged run file no longer keeps the later runs off the website.** game closed, overwrite the second oldest .run.fpk in BepInEx/config/ForestOverlay/runs/<spot>/ with zeros; start, pick the spot, Practice > SHARE > send saved runs: every other run is counted. (Uploads reach the live site: turn sending off, then empty the pending folder.)
- `dffb4064` **Downloaded website spots are no longer lost when the disk is full.** download two website spots, then a third, remove one, restart: the list is right each time and the segments folder holds no .tmp or .bak.
- `27372257` **A spot's paint is no longer lost when its file was busy as the spot was picked.** paint on spot A, pick spot B, hold A's file in the paint folder open from PowerShell ([IO.File]::Open(path,'Open','ReadWrite','None')), pick A, close the handle, paint a stroke: PAINT NOT SAVED shows. Pick B, then A: the old paint is there.
- `c16d6490` **A pinned run keeps its recording when the pin file is busy at a finish.** pin an old run of a spot with 7 or more runs, hold its pinned.txt open from PowerShell, finish a run: the log says the pins could not be read and "Practice recordings: dropped" does not come. The pinned run still has WATCH.
- `abc6ef3e` **Closing the game during a timed run keeps it as an unfinished run.** arm a timed spot with a checkpoint, pass it, Alt+F4. The log ends with "unfinished after ... (the game closed, 1 split(s) reached)"; at the next start TIMES > ALL has the grey line.
- `273723e1` **A full disk no longer sends half a run or half an attempt log to the website.** finish a run of 10 to 20 seconds and an attempt with sending on: both arrive as before, and the uploads and attempts folders hold no .tmp.

## T-1382 Hunt: uploads stuck, lost or sent twice

- `1a9cb6b2` **One attempt the website will not take no longer holds up every later attempt.** with sending on, finish or reset an attempt and let it be sent. Close the game, put a copy of its .attempt text with one report line changed back in uploads/attempts under an old file name (20260101_000000_000_<id>.attempt), start the game, make another attempt: the log says "log refused - HTTP 409" once and the new attempt is sent.
- `15780f31` **A new runner's first run is sent when its log goes up at the same moment.** on a test install with an empty [Site] Token and a new runner id, sending on: start an official run with the network off, wait for "could not register", switch the network on, finish. The log says "registered on" once, no 409 line, and both the run and the attempt log are sent.
- `335d0f36` **An attempt that ends while the website does not know the token waits, not lost.** back up the config, set [Site] Token to a wrong value, sending on, play an official run to its end: the finish screen says the site does not know this install and uploads/attempts holds the .attempt file. Close the game, put the token back, start it: the log says "log sent".
- `500ce4e9` **A run is not sent to speedrun.com twice when the window closes during SENDING.** never on the real site. With a fake key and speedrun.com blocked so that it hangs (firewall drop): SEND, F2 while SENDING, F8: the box still says SENDING, then NOT SENT with TRY AGAIN.

## T-1383 Hunt: spots replaced, brought back or moved by accident

- `b14bc638` **A loop spot with a checkpoint no longer says "end reached" right after the start.** draw a start zone and an end zone on the same place and one checkpoint elsewhere; jump into the zone from above, then walk into a flat one: the HUD says nothing of the end; come back without the checkpoint: it says so.
- `b9b16b43` **A copy of the spot file kept beside it no longer replaces the runner's own spots.** copy segments/my-segments.txt to "my-segments - Copy.txt", start the game, rename a spot, save a new one with F6, quit: my-segments.txt still holds every spot.
- `5ff3bf93` **Spots are not overwritten when their file could not be read at the start.** in PowerShell hold segments/my-segments.txt open ([IO.File]::Open(path,'Open','ReadWrite','None')), start the game, close the handle, save a spot with F6: the old spots come back in the list and stay in the file.
- `6fd97d02` **A deleted old spot (locations folder) no longer comes back at the next start.** put a line "Caves | Old spot | 1 | 2 | 3 | 90" in BepInEx/config/ForestOverlay/locations/my-spots.txt, start, delete Old spot, restart the game: it stays gone.
- `7d88d83e` **SAVE HERE that fails no longer moves the spot.** at the title screen pick a spot with a saved start, EDIT, SAVE HERE: "Load a game first."; load a game, F7: he stands where he did before.
- `bebdedaf` **Auto-restart and the run line survive another website spot's update.** download two spots on ONLINE, auto-restart on, start the first, then download a third mid-run: the finish still restarts and the run line stays.
- `2ca23691` **Restart from checkpoint no longer takes the last spot's checkpoint to another spot.** Checkpoint states on, run two spots with two or more checkpoints each, RESTART from checkpoint 1 of the first, go to the second, press the checkpoint key: the latest checkpoint loads, and its row says "(the hotkey's)" only after that.
- `65e172de` **A spot whose delete could not be saved keeps its times.** make my-segments.txt read-only, delete a spot with attempts, see "Delete not saved.", make it writable, restart: the spot has its times.

## T-1384 Hunt: loads that end in the wrong place, difficulty or without cannibals

- `d71ed29f` **Reload the save in place no longer keeps a spot's difficulty over the save's.** load a Normal slot, DEATHS = Reload save + IN PLACE, restart a spot captured on Hard, die: the log says 'in place cannot apply: the save is Normal, this game is Hard - the load sets it' and the game is Normal again.
- `0ac70328` **A restart just after a Full load no longer ends at the other spot.** two spots, the first 'with a load' and in a cave or the lab. Restart the first; the moment it is in game, restart the second: it says still loading. A moment later it restarts and he stays at the second.
- `8e16251c` **Cannibals no longer missing after a load soon after a spot's Full load.** DEATHS = Reload save, WITH A LOAD, slot on the surface. Restart a surface spot 'with a load', move, die within 2 s: after the reload the log has 'SetupHold: a family setup went through' and cannibals come.
- `bcb11fab` **A downloaded run spot whose start arrives later starts its run.** move a downloaded run spot's .fosave out of savestates/segments, restart it (teleport only), put the file back, restart: the log says 'Restart ...: a <category> run'.
- `5eb888ce` **A start state is no longer lost when saving over it fails.** capture over a spot's start, restart it (restores the new one), and savestates/segments has no .tmp or .bak left. Rename a start to <id>.fosave.bak, start the game: it is back, the log says 'put the previous copy back'.
- `b7d9fa8c` **A Keep loaded restart puts away what the start did not hold.** a lab spot with Keep loaded, saved with empty hands and an axe in the bag. Restart, wait 3 s, draw the axe, restart: hands empty, the 'kept loaded' line ends with 'the right hand emptied for the capture's'. With the lighter lit at the start it stays lit.
- `fc712b53` **A cutscene right after switching spots is no longer rushed through at 25x.** capture spot A about 30 s into Megan's transformation and spot B a few steps before its trigger. Restart A (Quick), restart B (Quick) at once, before A's cutscene begins, walk in within 20 s: the cutscene runs at normal speed with sound, and the log has no "fast-forwarded" line for A. Then restart A alone: it still skips to the captured moment.

## T-1385 Hunt: items, panels and bushes wrong after restarting an older spot, then a newer one

- `46963f7d` **Quick load: an item taken before a capture no longer lies there again after an older restart.** capture B beside a placed item (cash, tape), take it, capture A, Quick load B (item back), Quick load A: the item is gone, the log says "PickupKeeper: 1 pickup(s) taken again"; Quick load B again: it is back.
- `dceb47fd` **Quick load: a cave panel broken before a capture is broken again after an older restart.** capture B before a cave panel, break it, capture A, Quick load B (panel whole), Quick load A: the panel is gone, the restore line says "1 broken again (broken at capture)"; Quick load B: it is whole again.
- `d4d37c1c` **Quick load: a bush cut at one spot no longer stays gone (or stands again) at another.** capture B at a sapling, cut it, capture A, Quick load B (back), Quick load A: cut, two sticks, "bushes: 1 cut again (cut at capture)". Then title, load the save, Quick load A (cut), Quick load B: it is back.

## T-1386 Hunt: Settings loses typed values, the tab or the HUD profile; hidden key pair blocks a key

- `389bec86` **Ticking Views or 100% on Settings no longer jumps to another tab.** practice file, F2 > SETTINGS > GENERAL, tick Views and 100% on and off: SETTINGS stays the open tab each time.
- `aa25a244` **A runner name or hold length typed on Settings is kept when the menu is closed or another tab clicked.** F2 > SETTINGS > GENERAL, click Name, type a letter, press F2, open again: the letter is there. The same with a click on another tab, and with KEYS > Hold for. ESC while typing still puts the old value back.
- `c15657f8` **A crash while the HUD profile is saved no longer puts the HUD back to its defaults.** change the HUD, close the game, start it: the change is there and config/ForestOverlay/hud holds only .txt files. Then, game closed, rename Default.txt to Default.txt.bak and start: the HUD is as it was and the log says "HUD profile: Default.txt: put the previous copy back".
- `aaf39386` **A key pair of a switched-off feature no longer blocks the single key.** practice file; bind Paint to Shift + F7 and Go to spot to F7; switch Paint off; in game hold Shift and press F7: it goes to the spot. Paint on again: Shift + F7 paints and does not go to the spot.

## T-1387 Hunt: updates stuck, failing on slow lines or undone

- `75b7d0a7` **Updates tab no longer stands at CHECKING after the practice file downloads.** close the game, put an older ForestOverlay.Practice.dll beside the run file, start: "PRACTICE FILE DOWNLOADED" shows and Updates says UP TO DATE (or AVAILABLE), not CHECKING.
- `7499be54` **An update no longer fails on a slow connection.** limit the game's download to about 40 KB/s, Updates > UPDATE: the bar runs past 30 s and ends at DOWNLOADED.
- `22a99040` **The Updates window no longer opens by itself in the middle of a run.** a Dev build with [Network] DevUpdateBaseUrl on a local release that lists no DLL at first; start a run, then add the DLL: the notice shows, the window stays closed.
- `38d3e1f9` **RESTART TO INSTALL waits for the practice file's download too.** with the practice tools installed, Updates > UPDATE and ENTER the moment RESTART TO INSTALL shows: after the restart both files are the new version, no red notice.
- `1e94aee2` **A new install with ModAPI is not taken for an update after its one restart.** ModAPI game, no BepInEx/config/com.deter.forestoverlay.cfg, no ForestOverlay.Updater.dll in patchers, the run file alone: launch, restart: no NEW LOOK, no ForestOverlay.Practice.dll appears.
- `56ed0331` **The site's installer is no longer undone by an older download at the next start.** Updates > UPDATE, close the game (no restart), run the site's install line, start: the version is the installer's, no .pending is left.

## T-1388 Hunt: enemies' paths not updated after a load soon after a removed building

- `a5098a99` **Enemies can walk where a removed building stood again after a load.** in a save, destroy a building and Full load a spot within 5 s; in the new world destroy a building near the same place. The log must show "Pathfinding: graph update queued" about 7.5 s after it.

## T-1422 Hunt 2: files busy at the start, loads left half way, runs not saved

- `cc3b4ba4` **A HUD profile that could not be read is not written over with the defaults.** in PowerShell hold config/ForestOverlay/hud/<profile>.* open ($f=[IO.File]::Open(path,'Open','ReadWrite','None')), start the game: the default HUD. Tick a value in Edit HUD, then $f.Close(): within 2 s the own HUD is back and the file is unchanged.
- `fd7414c1` **Edit HUD: a value being dragged as the window closes keeps its place.** F2 > EDIT HUD, drag a placed value and press F2 with the button held; restart the game: the value is where it was dropped.
- `4fa1cb13` **Attempt counts, LiveSplit links and sent runs survive a file that was busy.** hold runs/<spot>/started.txt open in PowerShell ([IO.File]::Open(path,'Open','ReadWrite','None')), pick the spot, close the handle, start a run: ATTEMPTS is the old count plus one.
- `15e650ff` **Leaving the game during a spot's load no longer moves the player in the next one.** a lab spot with a Full load start: F7, and as soon as the game is in, Esc > quit to the title, load another slot: the player stands at that save's place, and the log says 'given up - the game was left before the restore was through'.
- `b81957ef` **Quick load: a lab spot loads the lab first after a restore that was cut short.** a lab spot with a Quick load start on a save that has not opened the vault: F7 twice in a row, both times the lab is there; quit to the title while the first loads, load the save again and press F7: the lab loads first.
- `63956bd0` **+ Checkpoint and TIMED at the title screen no longer make a zone at no place.** at the title, F2 > PRACTICE, a spot, + Checkpoint: 'Load a game first.' and no new row; in a game it adds one.
- `5b57613e` **A finished run that could not be saved says so on screen.** make runs/<spot> read-only for the user (deny Write), finish the spot: RUN NOT SAVED shows; allow it again, finish: no notice.

## T-1390 Hunt 2: empty pause menu after SAVE HERE, F2 and BACK

- `4cadd69a` **The pause menu is no longer empty after SAVE HERE, F2 and BACK.** in a game with a practice spot picked: Esc, OVERLAY, PRACTICE, SAVE HERE; wait for the save; F2, BACK, Esc: the list (CONTINUE, OPTIONS, OVERLAY, EXIT) shows. Then T-0744's: Esc, OPTIONS, close the menu from there, F2, BACK, Esc: the Options page alone, no list over it.

## T-1391 Hunt 2: attempt route map, times, dates and spots missing or wrong on the site

- `7fadb214` **The site's sign-in and admin tabs no longer draw over a page opened since.** open the admin tabs once, save a category: it reloads as before.

## T-1392 Hunt 2: official runs under the wrong category, rules or not at all

- `8b1c838b` **The Start key no longer runs a run-save category this version cannot read.** a test category with a run save and `end = event not-known-yet` picked, press F7: RUN NOT STARTED, update the tool first; nothing loads.
- `a8e59a6c` **A run-save run is filed under the category that was played, not its namesake.** two test categories named alike, both with run saves; Play the second: the attempt's report and page name its id.
- `ab829c05` **Automatically restart attempt on death takes a category's new version.** automatic restart on, start a new-game run, save the category on the site (a new version), wait for the notice, die: the log's next "new game start (death)" names the new version.
- `9f580cf2` **F7 while a death's reload is still loading no longer kills every later run.** run file alone, On death RESTART, Continue a save, die (twice when the first is the cave capture), press F7 while the save loads: "the reload on death gives way to the run start", the attempt stays open; F7 again: also.
- `c96de997` **An attempt that could not be queued no longer blocks held runs or loses a crash's log.** end an attempt with Hold back on: it arrives held; Hold back off: it shows. Kill the game 40 s into an attempt, start it again: the log says "never ended ... queued as it is" and the attempt arrives.
- `d102829d` **Offline, the categories and a run save's kept copy survive a full disk or a crash.** start online, Play a run-save category once, close; start with the network off: the categories are listed and Play starts from the kept copy.

## T-1393 Hunt 2: cleared times come back; a spot no longer timed is still timed

- `9d9f02b1` **Cleared times no longer come back at the next restart of the spot.** finish a timed spot, Go to an untimed one, CLEAR TIMES on the timed one, press F7 on it: the splits panel has no PB, the log says "Loaded 0 attempt(s)", and the next finish says NEW BEST.
- `fd0d5e44` **A spot whose TIMED is unticked is no longer timed until the next restart.** restart a timed spot, untick TIMED: the panel goes, the log says "disarmed - the spot is not timed any more", F12 does nothing and the free timer's key starts it. Tick TIMED and F7: armed again.

## T-1394 Hunt 2: category list PBs flicker, stale VS PB, ADD KEY stays armed, 0:60.00

- `71635ed2` **The Runs tab's category list shows every category's PB, steadily.** with a finished run in two or more categories, open the Runs tab and go back to the list: after a second or two every PB stands and does not flicker. Finish a run, open the list: the new PB is there.
- `d2c8ec19` **A board's VS PB column follows the local PB at once.** Upload off, a runner with a finished run that is not on the site. Open the category: VS PB is filled as soon as the runs are read. Beat it, open the category again: every difference is against the new time.
- `826eaa67` **ADD KEY of the input overlay ends when its page is left.** overlay on, Edit HUD > Input overlay > ADD KEY, click the page's title to go back, Profile > RENAME, type K: no K in the overlay's block. ADD KEY and then K on the page itself still adds it.
- `fe2f7d02` **A best time on the ONLINE spot list never reads 0:60.00.** the ONLINE list still shows every best as minutes and seconds with two decimals; the rounding itself is proved by the test.

## T-1560 F7 during a death's reload: the player could not walk (run file alone, uploads off)

- **The run start waits for the load.** On death RESTART, Continue a save, no attempt open, a category with a run save picked. Die, press F7 about 3 s later while the save reloads. The log says `Run start: '<name>' waits for the load under way`, then `waited N s for the load before it`, then the run's own load. In game `Time.fixedDeltaTime` reads 0.0167, W moves the player, the attempt has no flag. F7 again: the same. No line `the physics step was left at`.
- The same with a new-game category picked, and once at the title: Continue a save and press F7 while its loading screen is up.
- **A left-over step heals.** With a game loaded set `Time.fixedDeltaTime` to 9 over the bridge, press F7: `the physics step was left at 9 s by a load - put back to 0.0167 s`, the player walks.
- Practice file: Full load a savestate from the Practice tab while a save is still loading: refused, "the game is already loading"; once loaded it works as before.

## T-1561 An aborted run's time counted the next load

- Run save category, automatic restart on death: start, move, die after 2 to 3 s. The log's `unfinished after` is the time at the death, not about 10 s, and names `death`. The same for F7 during a run (`reset`) and a new-game category's death: the clock stops and reads ABORTED until the next start. Esc > quit to the title also stops it, by the older way: the log says `left the level` and ABORTED does not show.
- A finished run is still kept as finished, with its time.

## T-1562 A delete that says "not saved" changed nothing

- my-segments.txt read-only, delete a spot with attempts: "Delete not saved.", the spot is still in the list and picked, no .tmp or .bak beside the file. Move another spot's value with the file writable again, restart the game: both spots are there, the times too. Then delete it for real: gone after a restart.

## T-1563 A sapling cut by one spot's restart stands again at the other

- zsB captured with the sapling standing, zsA after it was cut. Title, load the save, restart zsA (cut, two sticks), restart zsB: `bushes: 1 back`, the sapling stands (a `CutBush2` within 4 m) and still does 5 s later. zsA, zsB again: the same. Cut it by hand after that, restart zsB: it stands.
- The same in the session of the capture: zsB, zsA, zsB, zsA, zsB (the last zsB was not in the first test).
- If it fails, look for `NatureKeeper: of 1 bush(es) a restore put back ... are gone again, ... near stand with no view` and note whether `find Sapling1_344` still lists the object and whether its LOD is enabled.
- The cause was not found, only what differed, so also: title, load, cut the sapling by hand (or `CutBush2.CutDown`), restart zsB. If that fails too, the fault is in a restore of another session's file, not in the cut.
- Once with a Full load for zsA, and once with a green bush.

## T-1564 The restart key takes the spot picked during a load

- zlab with a load, restart it; pick zsur while the load or its hold still runs; once in game press the restart key: zsur restarts. With nothing picked meanwhile the key restarts zlab. A Go to a row and then the key still restarts that row's spot.

## T-1565 Spots in a leftover .bak are not lost (the version after)

- Game closed: rename my-segments.txt to my-segments.txt.bak and hold it open in PowerShell (`$f=[IO.File]::Open(path,'Open','ReadWrite','None')`). Start the game: the spots are missing from the list. Add a spot: not saved. `$f.Close()`, change the new spot: all the old spots are back in the list and in the file.
- locations/my-spots.txt read-only with a line of a spot that was edited since: delete that spot: "Delete not saved."; restart the game: it is there with its edits.

## T-1395 The run timer on a long run

- Uploads off. Start a timed spot and a phone stopwatch together, stand still for 40 minutes, stop both: they agree to your reaction time (about 0.5 s).

## T-1595 A slowed-down replay late in a long run

- Watch a run longer than 70 minutes (the 40-minute stopwatch run of T-1395 left to go on will do), uploads off. Seek past 1:10:00, speed 0.1x: over 60 s on a stopwatch the replay's clock moves on 6 s (it was off before, most at a high frame rate). The same at 0.25x: 15 s. The body and the camera move evenly, sounds do not cut.

## T-1596 A replay does not mark the session as modded

- Practice file on, uploads off: WATCH any run to its end, ESC, wait 10 s. No "Mods: other code is running" line in the log, no "Mods:" on the HUD. Finish a spot run: its saved .run file has no "Mods Detected" line.

## T-1598 A shark's kill ends the run's time

- Uploads off. The log says `DeathHooks: 3/3 death hooks`. `Stats.HitShark 55` twice stands in for a real shark (the call `Fish` sends); a real one if there is one near.
- Run file alone, in a New game run, On death = the game's own death (a run from a category's run save ends at the title, as for every death): at the second bite the timer stops and the log says `Death (Real, ...)` once. With Restart run on death: the next attempt starts, no dead camera 7 s later. With Reload save: it reloads, the same.
- Practice file, at a spot, On death = restart the spot: back at the spot with full health, no dead camera within 15 s.
- A third bite within the 7 s: still one death in the log. Noclip and a spot waiting for the first move: two bites do nothing, as before.
- A real drowning in a run (stay under until dead): the timer stops at the death. One `Death (` line until the title is T-1602.

## T-1601 A spot restarted after a death in the water stays

Uploads off, practice file, On death = the game's own death. `Stats.HitShark 55` twice stands in for a shark.
- At a spot with a saved start: two bites, RESTART 3 s later. The log says `ended the game's death (KillMeFast pending)`; full health, the player walks, looks, jumps and opens the inventory; no dead camera and no title for 20 s.
- The same with the restart 9 s after the bites (dead camera on): `GameOver pending`, the same result.
- The same after a real drowning (stay under until dead), 3 s and 9 s after the death: the HUD (health, messages) is back both times, and nothing kills for 20 s. Swim again afterwards: air drains and comes back as always.
- A spot with no saved start, and a Go: two bites, then the key 3 s later: moved there, health 100, no dead camera, no title for 20 s.
- Open the book, two bites, restart 3 s later, and again with 9 s: the HUD is back both times, the book is out of the hands, the player can look up and down, and the HUD stays right after opening and closing the book. The same once with a death on land (a fall) and the book open.
- Die again at the spot after each: it counts as a new death.

## T-1602 One drowning is one death

- Run file alone, a New game run, uploads off: drown and wait for the title. One `Death (` line in the log, and one death in the attempt's log.
- Practice file, a spot's run being recorded: drown, wait for the title. One `Death (` line; the saved unfinished run holds one `death` event.
- A fall and a cannibal's hit kill as before, one line each.
