# forest.deter.cloud - reference

The site's reference detail, by feature. **Start at
[`docs/areas/site.md`](areas/site.md)** (what it is for, commands, the
formats, local work, which section here to read); the rules are in
[`site/CLAUDE.md`](../site/CLAUDE.md), the decisions in
[`docs/decisions.md`](decisions.md) *Site*. Decisions made while building
go to decisions.md; feature detail goes here.

## What is built (2026-09-27, live at https://forest.deter.cloud)

- `site/ForestSite`: `Store` (SQLite + gzip run files), `Runs` (upload
  rules, the
  JSON), `Program` (endpoints, rate limits, admin). Pages in `wwwroot`:
  spot list with search, a spot (map: zones, lines, ghost dots, the replay
  bar, full screen; runners board with map toggles; splits against a chosen
  run or the best segments; older route versions as links), about. Phone width checked.
- `site/ForestSite.Tests`: 16 end-to-end tests (register, upload, board,
  golds, duplicates, refusals, moved zone = new route, flag, community,
  submissions + replace + refusals, page routes, admin tokens / log, spot
  delete). `dotnet test site/ForestSite.Tests` - stop a running
  `forest-site` preview first (it locks `ForestSite.exe`).
- Checked locally with the author's real `s-splitstest01` attempts: all 6
  accepted (route fingerprints match the plugin's).
- API: `GET /api/spots`, `/api/spots/{id}`, `/api/spots/{id}/{route}/runner/{runner}`,
  `/api/runs/{id}` (path `[t,x,y,z,speed]`), `/api/runs/{id}/file`
  (`?packed=1`: packed by `Data/RunPack`, what the plugin asks for),
  `/api/spots/{id}/{route}/board.txt` (each runner's best as text for the
  plugin, `Data/SiteBoard`; runs under review left out);
  `/api/spots.txt` (the plugin's Website spots, `Data/SiteSpots`: a
  `spot|...` line per runner spot, then `owner|<id>|<runner id>` - the
  runner who first uploaded on it, so the plugin adds a runner's own spot
  back into their own list, T-0265; `/api/spots` has `owner` too, and
  `bestBy`: who holds `best`, by the name the spot's board shows, T-1311;
  then `version|<id>|<16 hex>`, I-0330: opaque, changes when the spot's
  `.foseg` without `?state=` does, its `exported` time aside; the plugin does
  not read it yet);
  `POST /api/register` `{runner, name}` -> `{token}`, `POST /api/runs`
  (a `.foseg` with `[attempt]`s, as text up to 16 MB or packed by
  `Data/RunPack` up to 32 MB of text, or one run in parts (`Data/RunParts`,
  T-1235) up to 128 MB, kept on disk as `<id>.run.fpk`; Bearer token; answers `startstate:
  "wanted"` when the route has a `startstate` hash and the site no data -
  the plugin re-sends the bundle with its `[startstate]`, kept per route
  in `<data>/startstates/` only from the route's owner and when its data
  hash matches, served by
  `/api/spots/{id}/foseg`; T-0194; `?state=<sha-256>` serves the newest
  route holding that start state - a run-spot category's save, T-0638;
  without it the newest route's own start hash stands in, T-0734),
  `POST /api/submissions`
  (-> `{id, replaced}`); the runner's own data with the same token
  (T-0478; each logged as `runner <id>`): `POST /api/runner/rekey`
  `{runner}` (the plugin's one move from the old Steam-id hash to its
  random id: runners row, runs, owned routes, submissions and attempts
  take the new id, stored `.run` texts get their `runner|` line
  rewritten; attempt logs keep theirs - it is inside the hash chain;
  409 = the id is someone's; the old id is never logged);
  **one runner across installs** (T-1059): runner ids linked to the same
  speedrun.com account count as one runner everywhere a time is ranked or
  counted (`Store.Persons`, the latest link stands for them; banned ones
  apart) - spot boards, runner counts, PB posts, category boards, the
  official list; `board.txt?runner=<id>` (spots, categories) answers the
  asker's row under the id they asked with. A runner with no link who lost
  their token (a reinstall before the game kept a copy) is joined by an
  admin: `POST /api/admin/runners/{from}/merge/{to}` (the Runners tab
  offers it between entries of one name) moves every row, keeps a run both
  hold once, drops `from` and its token, cannot be undone; 404 unless both
  exist, 409 when one is banned,
  `GET /api/attempts/{id}` (and `/log`, `/code/{c}`) of a reset or
  unfinished attempt: only with its runner's Bearer token, their browser
  session or an `X-Admin-Token`, else 404 "no such attempt" (T-0650);
  hold back (T-0292; the switch is in the game, the site has none): a
  `.foseg` header `hold = yes` (`SegmentBundle.Hold`), `POST
  /api/attempts` `{"hold": true}` and `POST /api/attempts/{id}/log?hold=1`
  (an attempt started offline) mark an upload held: stored and judged on
  arrival as any (`held` + `released_ms` on `runs` and `attempts`), but in
  no board, count, rank, 0.8x review best, `/api/runs/{id}` (404), PB post
  or Official / category board; admin lists tag it "held back"; a
  finished held attempt's page opens by its link with a "Held back" badge.
  `GET /api/held` (Bearer) -> `{runs, attempts}` still held; `POST
  /api/held/release` (Bearer) shows them all -> `{runs, attempts}`
  released, and with `?discord=1` (the runner's yes, as for an upload)
  posts each spot's PB that beats the runner's best shown, official spots
  first, with the run's own date (embed timestamp and "Run on 14 Oct 2026, held
  back until now"); the view says so (`held`, `heldUntil`);
  runner sign-in (T-0652): `POST /api/runner/signin` (Bearer -> `{code,
  seconds}`, one use, 2 minutes; the game opens `/signin#<code>`, the
  code in the fragment so no log or referrer holds it), `POST
  /api/signin/who` `{code}` (`{runner, name}` without spending the code, so
  the page asks "Sign in as X?" before it signs anyone in; no question when
  the browser is that runner's already), `POST
  /api/signin` `{code}` (sets the `forest_runner` cookie: HttpOnly, Lax,
  Secure off localhost, 30 days; 400 for a used or old code), `GET
  /api/me` (`{runner, name}`, nulls when not signed in), `POST
  /api/signout` (ends the session on the site); own rate limit, 60 an
  hour; sessions follow a rekey; speedrun.com (T-0653; `SpeedrunProfile`
  asks `GET /api/v1/profile` with the key, never stores or logs it):
  `POST /api/src/link` `{key}` (a game-signed-in session; links its
  runner id to the account, `src_links`), `DELETE /api/src/link`,
  `POST /api/src/signin` `{key}` (any browser; a session that sees every
  runner id linked to the account; 404 when none is linked, 400 for a
  refused key, 502 when speedrun.com does not answer); `/api/me` adds
  `src`, `canLink`, `keyPage`; `GET /api/runner/src` (Bearer -> `{linked,
  id, name}`, the game's Settings > General name, T-0750);
  `POST /api/runner/src` `{key}` (Bearer; the game links its runner id
  with the runner's pasted speedrun.com key, no browser step, T-1010:
  401 for an unknown token, 400 for a refused key, 502 when speedrun.com
  does not answer; the key is used once and never kept);
  `DELETE /api/runs/{id}`, `DELETE /api/attempts/{id}` (404 for another
  runner's), `DELETE /api/runner/data` (every run and attempt, and each
  spot they own that has no other runner's run; the registration stays)
  -> `{runs, attempts}`; `/api/admin/...` with `X-Admin-Token` (own rate
  limit, 120 / min): `check` (`{name, owner}`), `submissions[/{id}[/{status}]]`,
  `flagged`, `runs/{id}/hide|show|unflag`, `DELETE runs/{id}`, `runners`,
  `runners/{id}/ban|unban|reset-token`, `DELETE spots/{id}`, `log`,
  `perf[?plugin=]` (the Performance tab's numbers, read-only), and
  the owner's `admins` (GET / POST a name -> `{token}` / `DELETE {id}`).
  Every non-GET admin call is logged (`admin_log`) by the auth filter.
- **Runner performance sampling** (T-0953; `Perf.cs`, `Store.Perf`): a run's
  `.run` text (`perf|...` lines, parsed by `AttemptFormat` into `Attempt.Perf`)
  and a run mode attempt's log (`[perf]` after `[report]`, `Replay.Perf`, not in
  the hash chain) may carry a summary (`src/Data/PerfSummary.cs`, linked in and
  on `site.yml`'s `paths:`). Kept on arrival in `perf_summaries` (one per run /
  attempt: kind `run` | `attempt`, ref, runner, plugin version, PC and settings,
  GC / heap, lost rows, the hitch rule) with child rows `perf_areas` (+ the
  histogram text), `perf_splits`, `perf_hitches`, `perf_bursts` (the plugin's
  aggregates of the hitches past its 500-row cap, `perf.burst` lines), `perf_loads`,
  `perf_phases` (T-0967: per area / split, ms by phase: wait, physics, scripts, render, and the
  physics-step frames; `perf_hitches` / `perf_bursts` also have a `phase` column, added by the
  `HasColumn` migration). **Where the frame time goes** (top of the Performance tab; JSON `phases`:
  `all`, `byArea`, `byCpu`, `byGpu`): the share of the main thread's frame time by phase and a plain
  label of the biggest (`Perf.Label`: CPU: scripts, CPU: physics, Graphics: rendering, Graphics: GPU
  wait; physics (physics + early scripts of a step frame) + scripts are the CPU side, render + wait the graphics side). Unity 5.6 cannot time
  the GPU, so the page says GPU time is inferred from the main thread's wait at present. Burst
  tables get a "Mostly" column (the phase most of the hitch time fell on; JSON `mostly` on the
  hitch tables too). A summary from before has no phase rows and adds nothing there. A summary with vsync on or an fps cap
  (`vsync > 0` or `fps_cap > 0`) is left out of `phases` (the labels and the shares): its wait at present is
  mostly idle time to the cap, so a capped fast PC would read "GPU wait"; `phases.capped` counts them and the
  page note says so. No section =
  nothing kept (old plugins); a bad one is logged and skipped, never a failed
  upload. Deleting a run / attempt / runner's data / spot, or renaming a runner
  id, takes or moves its rows. **/admin -> Performance** (`GET
  /api/admin/perf[?plugin=<version>]`): **stutter bursts** by cause and by
  place (author 2026-12-19: one big hitch beats a stream of small ones). A
  burst = one summary's hitches in a row where the gap from the end of one
  (run ms + length) to the start of the next is under `Perf.BurstGapMs`
  (1000 ms); a lone hitch is a burst of 1 (`Perf.Bursts`). Each has start,
  span, count, total hitch ms, worst frame, area / 50 m cell (where it starts)
  and its causes (it counts under each). Rows: bursts, runners, median hitches
  per burst, median / worst span, total hitch ms, worst frame (shown as name, Mostly, Span =
  median / longest, Hitch time, the counts, so the answer shows on a phone; I-0287 / I-0290), sorted by how
  long a burst lasts (worst span in the row, then total hitch ms; `Perf.BySpan`)
  so a long stream of small hitches ranks high. A `perf_bursts` aggregate (hitches
  past the plugin's row cap, grouped by the same gap rule) counts as a burst of
  its own, not merged with a row-built one beside it. Past the plugin's 256-aggregate cap a hitch more than 1 s from the last aggregate's end is only tallied (`perf.overflow|count|total ms|worst ms`, columns `overflow_*` on the summary): shown as one line on the page (JSON `overflow`), never ranked or given a span (JSON `burstsByCause`,
  `burstsByPlace`, `burstGapMs`; the old per-hitch tables stay in the JSON as
  `hitchesByCause` / `hitchesByPlace`, not shown). **Loads** (new game,
  restart, save load: the game's load flag down) and **Cave and endgame
  crossings** (area change until frames settle near the pre-crossing median:
  streaming, not a load screen) are two tables; `load` = unknown. Then fps / p50 / p99 by
  area and by CPU (histograms merged, so a p99 is of all frames). A runner's own
  page does not show their summary yet (kept off the public attempt page: it
  names their CPU / GPU).
- **Bot settings** (T-0028, `BotSettings.cs`; design docs/knowledge-bot.md
  *Bot settings page*): the owner's **Bot** tab on /admin (`GET / PUT
  /api/admin/bot`, owner only, validated, one JSON in `bot_settings`, a
  revision per save). The bot has its own token (`FOREST_BOT_TOKEN`, header
  `X-Bot-Token`, unset = 403): `GET /api/bot/settings` -> `{rev, settings}`
  (`channels`, `dms`, `perHour`, `perDay`, `models`, `thinking`,
  `queueChannel`; a missing field = the bot's .env default) and `POST
  /api/bot/report` `{version, rev, channels:[{id,name,guild,category}]}`,
  channels in Discord's sidebar order (`SeenChannel.InDiscordOrder`; the
  page groups them server > category > channel and shows "applied rev N";
  a report older than 5 minutes - the bot reports each minute - turns the
  line red: "Bot silent since <time> - its last report: ...", T-0155).
  No secrets pass through. Edits are held until **Save changes** on a
  Discord-style unsaved-changes bar (Reset beside it); while it shows, tab
  links, Back and Sign out are refused (the bar turns red and shakes) and
  closing the page asks - `unsaved` / `leaveRefused` in app.js, the bar
  `unsavedBar` in admin.js (T-0231: the author's untick was never saved,
  the old Save sat below the fold). The **Categories** tab uses the same
  bar (T-0236): open editors are kept across redraws, a changed one will
  not close, its Save (new version) saves every changed editor (each a new
  version; a validation message stays under its form), and Check
  speedrun.com now / New category / Accept / Keep ours are refused while
  changes are unsaved (they reload the list).
  The bot side (poller, live reload, cache): docs/knowledge-bot.md.
- **Clean paths** (author, 2026-09-27: the `#/` "doesn't look clean"):
  `/spot/<id>[/<route>]`, `/practice`, `/install` (`/about` redirects
  there), `/signin`, `/admin[/<tab>]` - the server answers
  each with the page (mapped by name: the fallback skips paths with a
  dot, and old ids have dots); links move by `history.pushState`; an old
  `#/...` link is rewritten on load (plugins before v0.24.158 open those).
- **The admin page** (`/admin`, not in the nav; `wwwroot/admin.js`): the
  admin token typed once, kept in that browser's localStorage. Tabs:
  Submissions (the `[segment]` block, start state size, Download as
  `<slug>.foseg`, Approve / Reject / Back to open; after Approve the three
  publish steps), Under review (flagged runs: Looks fine = unflag, Hide /
  Show, Delete with a second click), Amber runs (approve an amber
  official attempt, or take it back - *Official runs*), Spots (Delete a runner's spot with
  all its runs - an accidental upload; community spots are refused, and a
  deleted spot returns if its owner uploads on it again), Runners (runs,
  last upload, Ban, Reset token with a second click), Activity (every
  change: who, what, the answer's status - `admin_log`); the owner also
  has Bot, PB posts (where community, run and runners' spot PBs are
  posted in Discord, *Spot categories, owners deleting spots, Discord PB
  posts*) and Admins.
- **Admins (author, 2026-09-27: not one shared key):** the env token
  (`FOREST_ADMIN_TOKEN`, in `/opt/forest-site/.env` on the VPS) is the
  **owner**; the owner's Admins tab makes a named `fa_...` token per admin
  (shown once, only its hash kept - `admins`), and revokes it. Admins can
  do everything except manage admins. Locally the `forest-site` preview's
  owner token is `local-admin`.

The plugin side is done (v0.24.153-154, `Modules/RunUploadModule`):
each finished timed run is queued on disk and uploaded, once the runner
ticks My runs (the first-start box or Settings > General, off until then,
T-0457 / T-0748: one switch for runs and attempts); Settings > General
also holds the queue's state and Delete my runs (DELETE
/api/runner/data); a spot's saved runs are sent from Practice's Share row.

## How spots get onto the site (2026-09-27)

- **A runner's own spot** appears by itself under "Runners' spots" with
  its first uploaded run (the upload carries the segment).
- **The spot's owner** is the runner who first uploaded a run on it
  (`routes.owner`, 2026-09-27): shown as "by <name>", and only they
  change its name, category and description (maks: a rename in game did
  not reach the site): by a sent edit, or by a run on zones the site has
  not seen; until the first sent edit any run of theirs does. The game sends the owner's
  edits by themselves (T-1321): a `.foseg` with **no `[attempt]`** to
  `POST /api/runs` changes a spot that is here and theirs (`Runs.SendSpot`,
  answer `spot: "taken"`; else 422, so it never adds one). `routes.sent`
  says when: the route sent last is the spot's current one whatever is run
  after (`Runs.Newer`), listed with no times until its first run; the
  earlier routes keep their boards. An owner is a person, not an install:
  ids linked to one speedrun.com account change and delete each other's
  spots, and `/api/spots.txt?runner=<id>` names the asking id as the owner.
- **Community packs are sunset** (author, 2026-12-08, T-0563): the repo's
  `community/*.foseg` packs and their download are gone; the site clears
  any route an earlier start marked from one. Runners' spots stay.
- **Uploading a spot from Practice (T-0495, author 2026-11-28):** the
  Share row has *Upload saved runs* (the selected spot's own saved runs,
  queued as the Runs tab's button does), *Open on the website*, *Delete
  from the website* and one status line: on the website (from the
  `/api/spots.txt` list, owner line included) or why not - no start and
  end (only a timed spot uploads), sending off, token refused (the site's
  admin can reset it), runs waiting, nothing finished yet
  (`Data/SpotUploadStatus`). The old *Submit to community* button is gone
  (v0.24.158-); the author makes community spots by hand from Export. The
  site's `/api/submissions` and `/admin` list stay for now, with no
  plugin sender.

## The photo map (2026-09-27 / 28)

Top-down photos of the whole island, the map's Photo / Ground layers,
with a Water switch.

1. **Capture** (game, bridge, ~25 min): `call BepInEx_Manager
   OverlayPlugin._host._modules[debugview].AerialStart -1750 -1742.631 1750
   1757.369 218.75 4 4 320` (x0 z0 x1 z1 tile settle rangeScale sunTime);
   read `_aerial.Status`. Writes `config/ForestOverlay/aerial/`
   `{canopy,ground}/<ix>_<iz>.jpg` + `tiles.txt`. Every tile, sea
   included, at one exposure (v0.24.178: `_aerial.ExposureEv`, -3.5 -
   game-notes *Eye adaptation*). The game's ocean never shows in these
   frames (game-notes *The ocean from above*). A test capture of one tile
   overwrites `tiles.txt` - recapture before the next bake. **The weather
   changed the light mid-run** on v0.24.178 (an overcast sky: rows 1.6x
   darker from the moment it rolled in, twice); v0.24.179 holds it clear
   (the start line says `weather held clear`, the progress lines show it).
   The bake still prints `WARNING: capture row N ...` for a step. **The
   player's state is in the frame too** (the camera is the game's): since
   v0.24.180 the player is kept fed / watered / rested per tile and the
   camera's blood / frost / grey overlays are held off; lakes switch to a
   black stand-in by `LOD_GroupToggle`'s own distances, scaled by
   rangeScale too; the far plane reaches y -320 (the sinkhole's floor).
   A full run took 17.5 min on 2026-10-01 (v0.24.180). **The south
   edge's mountains** (models past the terrain, up to y ~1100) had the
   camera, 400 m over the terrain (y ~650), inside them: their tops cut
   away by the near plane while still casting shadows on the snow (the
   author's "overlook's shadow", 2026-10-02). Since v0.24.221 a tile's
   camera clears the tallest renderer over it too (log: `camera raised to
   y ...`, 8 renderers, the south rows); a test of tiles 8_0 / 9_0 drew
   the mountains whole. **Capture from the surface's own light**: Slot 1
   loads in the endgame lab, and before v0.24.222 a `tp` out left the sun
   off (cave lighting - every tile 3-15x darker, author spotted it); the
   capture now logs a warning when the sun is off. Check one tile against
   the old capture before a full run (the plane wreck tile 9_12: mean
   ~(84, 93, 57)). Recaptured 2026-10-03 on v0.24.222 (17.4 min, 1200 px,
   max graphics; the two south rows' cameras at y ~1500). The long N-S
   shadow south of the map's middle (tile 9_0) is real: the snow mountain
   model west of it (to y ~440) casts it, and it moves with `sunTime`.
   Retake
   rows N+ with `AerialStart -1750 <z0 + N*218.75> 1750 1757.369 ...` -
   its files are numbered from row 0 again and it overwrites `tiles.txt`,
   so back the folder up first, rename the new `<ix>_<k>` to `<ix>_<k+N>`
   and put the full `tiles.txt` back (done this way on 2026-10-01).
2. **Bake**: `python scripts/aerial-bake.py` -> `site/aerial-out/` (not in
   git; pyramid L0-6, 256 px; `canopy` / `ground` get the water drawn,
   shaded by depth: the sea from the terrain's heights - every pixel below
   41.5 except the sinkhole (the inland basins are water in the game:
   teleported into five, underwater, 2026-10-03) - and the lakes from the
   3D world export (`site/world-out`: every "The Forest/Water" model but
   the caves' `LakeCaveNew`, any area - the middle's lakes are one plane,
   `BigLake_v2` at y 48.4, filed under caves; the sinkhole's pool against
   its floor model, the terrain being a hole there); `canopy-dry` /
   `ground-dry` are the capture as it is: the Water button;
   `aerial.json` carries `build`, the tiles' `?v=`). The server refuses
   a file asked for with another build's `?v=`, and any `?v=` while the
   json is missing (mid-upload) - 404, `no-store` (`MetaBuild`, gotcha 71).
3. **Upload** (owner token): `python scripts/aerial-upload.py` - chunks
   under 90 MB to `/api/admin/aerial`, the first clears the folder.

## The 3D world (2026-09-28)

The game's own models and collision in the spot page's 3D view
(`wwwroot/world3d.js`; every kind of model - trees, rocks, props, pickups,
`kindOf`: layer + mesh / material names - and no collision; the switches went
with the redesign, T-1289: one look for everyone, `forest3d.world.show(kind,
on)` for a check), streamed in 250 m
chunks within 700 m of the camera's target, one InstancedMesh per model.

1. **Pooled objects** (game, bridge, <1 s): `call
   static:ForestOverlay.Game.WorldDump Write` ->
   `config/ForestOverlay/world/spawned.txt` - every LOD placeholder (trees,
   bushes, saplings, rocks, cave walls; not greebles under `Pooling`) and
   its prefab's parts. Only needed again after a game update.
   **Endgame area members** (v0.24.182, in the endgame - its scene
   loaded): `call static:ForestOverlay.Game.WorldDump AreaMembers` ->
   `world/area-members.txt`, what each area switches on (below). Every
   `placed-*.txt` / `greebles-*.txt` in that folder goes into the export:
   keep diagnostic `Placed` dumps elsewhere (gotcha 78).
2. **Export** (offline, ~5 min with the far copies, `pip install UnityPy meshoptimizer`):
   `python scripts/world-extract.py export` reads the scenes from the game's
   files (level2 main, 7 endgame, 11, 15-30 cave props) + spawned.txt ->
   `site/world-out/` (not in git): `world.json` (materials, meshes, models,
   chunks, files, `build`; `version` 3) and `b/<i>.bin` - every mesh,
   texture and chunk of instances packed (*Load size* below). `stats [level
   ...]` prints what a scene holds. The format is in the script's
   docstring; the packing and the far copies in `scripts/world_pack.py`'s.
   `python scripts/world_pack.py repack <world> <new folder>` packs an
   existing world (any version, e.g. the live one downloaded) the same way
   without the game - a new `build`.
3. **Upload**: `python scripts/aerial-upload.py --world` (to
   `/api/admin/world`, clears first; `world.json` last). Files are named
   by index, so the server refuses another build's `?v=` and every `?v=`
   mid-upload (404, `no-store`, `MetaBuild`); `world3d.js` re-reads
   `world.json` per 3D view and starts over when a file is refused
   (`stale()`, gotcha 71). A tab open across an upload recovers by itself.

**Load size** (2026-10-01 / 02, cloud sessions):
- **`version` 3 - one set of files** (2026-10-02, `scripts/world_pack.py`):
  every blob - a chunk's instances, a mesh, a texture (only the variant the
  page reads) - in `b/<i>.bin`, 4-byte aligned, its place `[file, offset,
  length]` (a mesh's / chunk's `at`, `textures[i]` = [jpg, png]). Grouped by
  the chunks that use it: a chunk's instances and what only it uses in its
  area's 500 m cell, what 8+ chunks use in the area's common files, what a
  few use in a 1 km cell of their mean column; cut at 8 MB. Picked by
  simulating layouts over 25 views of the live world (cells of 500 / 750 /
  1000 m, packs of 4 / 8 MB): fewer requests always cost bytes - a cell
  reaches past the view's 700 m (a prefetch: a pan loads it anyway).
  Measured on a local site with the live world (`scripts/site-measure.py`):
  the Labskip view **188 -> 60 requests, 38.6 -> 41.9 MB** on a desktop,
  pixel for pixel the same picture; other views 241-388 -> 79-97.
  **Live since 2026-10-02** (repacked from `site/world-out` with
  `world_pack.py repack`: 167 files, 60 LODs, 286,233 -> 104,760 triangles
  in 22 s; uploaded as 168 files, 60.4 MB): the live Labskip view measured
  **60 world requests (59 `b/` + world.json), 42.0 MB, 4 s** on a desktop
  (`SITE=https://forest.deter.cloud site-measure.py view live desktop`), the
  same picture; Collision loaded on its click (the switch went with T-1289). Versions 1 (one file per
  mesh) and 2 (`p/` mesh packs + `q/` texture packs) are still read; a page older than
  version 3 shows no world for its json (no errors) - deploy the site
  before uploading one.
- **Far copies** (2026-10-02, live; every device): 90% of a view's
  triangles are 400 m+ from the target, so each mesh of 200+ triangles a
  rendered model draws gets a chain of lighter copies, each with its error
  `e` in mesh units (`meshes[i].far` = their indices, lightest last; a
  copy's `of` = i). world3d.js draws an instance with the lightest copy
  whose error, at its scale and distance from the camera (to its bounding
  sphere), is under `FAR_PIXELS` (1) of the drawing buffer - the Detail
  button's density moves the switches out by itself. Each such model is one
  InstancedMesh per copy, its instances dealt out by `split()` (when the
  camera moved 2 m+ or the focal length changed, at most every 400 ms; only
  a model whose instances changed copy is rewritten; ~4 ms for 46k instances
  from scratch on a desktop, 0.6 ms when nothing changed), each culled by a
  sphere round its own instances. Collision keeps the full mesh.
  `forest3d.world.setFar(0)` = full meshes only (site-measure `NOFAR=1`).
  The copies (`world_pack.py far_copies`, 16 s for the world): solid parts
  simplified by **meshoptimizer** as far as an error allows (border edges
  stay on their borders; fast-simplification slid branches' open ends up
  the branch - whole branches went, and every tree's error was metres);
  leaf cards (cut-out pieces of <= 64 triangles) thinned - 60 / 35 / 20 /
  10% kept, each grown by 1 / sqrt(keep) about its centre so the canopy
  keeps its cover (error: how far a grown card reaches past its old edge);
  each copy the lightest pairing for its error, kept only under 70% of the
  triangles before it (50% was tried: 26% more triangles, no faster). A copy
  that moves no vertex is **shared**: indices only, over the full mesh's
  vertices and normals. 3,185 copies of 931 meshes, 18.6 MB raw (11.6
  shared), beside their mesh in its file. Measured live, same views (four
  surface lookFroms, `site-measure.py`): **101.2M -> 33.0M triangles**,
  48.3 -> 46.0 MB, 91 -> 92 requests; the 4080's frame 11.2 -> 6.8 ms
  (a pixel read back after each; the draw calls 528 -> 663 cost ~1 ms of
  submitting - a desktop GPU is not triangle-bound, a phone's is); Labskip
  on a phone viewport 67.9M -> 23.1M, 61 requests, 40.1 MB. Pictures: 1-3%
  of pixels differ by more than 8 levels (far canopies, cliff edges), the
  same by eye at 2x. Seen by the author on a MacBook and an iPhone 13 mini.
  **View-cone culling** (2026-10-02): `split()` also leaves out a far
  model's instances whose sphere is outside the view cone (forward + the
  screen corner's half angle) widened by `CULL_MARGIN` 30 deg; turning
  `CULL_TURN` 10 deg re-picks at once (past the 400 ms limit), so only a
  turn of 20 deg+ between two frames can show a gap at the edge. Models
  without far copies (small meshes, collision) still draw whole. Labskip
  fit, local site: desktop 23.5M -> 5.6M triangles, 761 -> 460 draw
  calls, 7.8 -> 3.5 ms a frame; phone viewport 23.1M -> 3.5M, 695 -> 354,
  8.1 -> 2.8 ms; the pictures identical (<= 0.001% of pixels).
  **Every model culled per instance, and under the ground** (2026-10-02):
  a model without far copies goes through `split()` too (one level: culled
  or drawn), so its draw call goes when none of it is in view. And with
  the camera above opaque terrain (`fade` 1, `aboveGround`: higher than
  every height sample within `COARSE_MAX` of it), an instance wholly below
  the drawn terrain (`underGround`: its sphere's top under the lowest
  sample within `COARSE_MAX` of its footprint, block minima of 8 x 8
  samples) is not drawn unless the line from the camera to it passes over
  a hole, seen from above (`overHole`: 183 boxes round the sinkhole,
  widened by the cells the coarse terrain leaves out) - a line from above
  the terrain to below it crosses the drawn terrain, or goes through a
  hole. Measured (local site, desktop, `NORUNS=1`, one view per run - the
  script reads its counters at the end): plane wreck (360, 75, 1050) 461
  -> 305 draw calls, 13.2M -> 9.8M triangles, 5.1 -> 3.9 ms; overview
  (500, 80, 500, dist 600) 498 -> 293, 18.7M -> 13.5M, 5.4 -> 4.4 ms;
  saplings at y 100 453 -> 412; Labskip fit 460 -> 424, 5.6M -> 3.9M, 4.0
  -> 3.3 ms. Pictures identical (0.000% of pixels) with the surface
  opaque; underground (the surface faded) 0.2% differ - the see-through
  surface pieces blend in another order (three.js sorts them by their
  bounding sphere, which culling moves), neither more right.
  **Tighter, the same day**: `aboveGround` asks only the aligned 4 x 4
  cells under the camera's near plane (every drawn cell, step 1 / 2 / 4,
  lies in one; reach = near / cos(corner), `update`'s new `near`) - the
  10 x 10 window round the camera failed for a camera 1-2 m over a slope,
  so ground-level views never culled. `throughHole` (was `overHole`) counts
  a hole only when the line is lower than its box's highest sample while
  over it, and only when the line was not already under the terrain before
  (marched in blocks). Local site, `NORUNS=1`: tree spot (428, 78, -4) yaw 0
  634 -> 560 draw calls, 20.5M -> 18.9M triangles; yaw 180 362 -> 300;
  into the sinkhole (yaw 270) 484 -> 468; above it (300, 150, 60) 360 ->
  332; plane wreck / saplings at ground height unchanged. Pictures
  identical (0.000%; ~5 pixels differ between two runs of the old code
  too). Lines that really go down the sinkhole stay drawn - the next cut
  there would need the sinkhole's floor (a world model, not the heights).
  **BatchedMesh by material: tried and dropped** (2026-10-02, not
  shipped). A model with fewer than N instances went into a BatchedMesh
  per material + kind (each instance an item, split() switching its copy
  or hiding it). Local site, desktop Edge (D3D11, `WEBGL_multi_draw`
  present), `NORUNS=1`, submitting ms: tree spot 4.4-5.1 -> 11.0 (N 16) /
  9.7 (N 2), plane wreck 2.3 -> 9.7 / 6.3, overview 2.6 -> 10.2 / 6.9,
  Labskip fit 2.6 -> 9.9 / 5.3; draw calls barely fell (1196 -> 891 /
  1113). Why: (1) ANGLE runs a multi-draw as a loop - an item costs about
  a draw call (2689 items in 356 batches took 8.4 ms, the 548 instanced
  calls 2.5 ms), so a 2-15 instance model became several items instead of
  one instanced call; (2) materials barely repeat: 951 materials, 761
  distinct looks, 623 distinct textures; 532 materials in the tree view
  for 1196 calls - the floor for any per-material batching. The draw
  calls follow the textures: the next lever would be texture arrays /
  atlases in the export (models of one shader sharing a material, the
  layer per instance), an export-side job - only if frame times call for
  it (desktop 4-8 ms now). The batched code was not
  committed. Before (same day): 60
  phone-only copies within 2 cm (70.6M -> 67.9M; a quarter everywhere had
  holed the trees and sunk Cave 6's floor).
- **Collision is fetched when shown** (2026-10-02; since T-1289 only
  `world.show("collision", true)` from the console or a script asks for it): every collider's
  mesh was fetched and built, hidden; now a rebuild that finds a collision
  mesh missing fetches it ("loading...") and builds the model when it is here.
- `python scripts/world_pack.py test` checks a synthetic world round-trips
  (every blob's bytes, alignment, a repack) and its far copies (a hill's
  shared and facing up, a bush's thinned cards covering 80-125% of the
  leaves, lighter and erring more each, beside their mesh);
  `... synthetic <out> [1|3]` makes a 9-chunk world near the tree spot to
  upload to a local site.
- **Brotli + gzip**: the upload writes `x.br` and `x.gz` beside each
  `.bin` / `.json` when smaller (`Precompressed.cs`, both at the smallest
  size, via a `.tmp` name so a request never gets half a file); a client
  taking `br` gets the Brotli copy, else one taking `gzip` the gzip one
  (`Content-Encoding`, `Vary: Accept-Encoding`, the original's type; same
  `Cache-Control`, `?v=` refusal, ETag / 304). Brotli since 2026-10-02
  (~10% off the meshes); the world already on the server got its `.br`
  copies from a one-time startup pass (`Precompressed.Backfill`, logs
  `World: n Brotli copies written`). Measured live: b/0.bin 221 KB gzip ->
  197 KB br. Cloudflare does not compress `application/octet-stream`
  itself, and it fetches the Brotli copy from the server: a client
  sending only `gzip` now gets the file **uncompressed** (Cloudflare
  decodes, never re-encodes) - every browser sends `br` over HTTPS, so
  accepted; `curl -H 'Accept-Encoding: gzip'` measures that, not what
  visitors get. `.gz` / `.br` names are never
  accepted in an upload. The server compresses before it answers, so
  `aerial-upload.py --world` sends 16 MB chunks (a 61 MB one ran past
  Cloudflare's 100 s: HTTP 524 with the world already cleared - rerun the
  upload). Locally, an upload right after a start can race the startup pass
  over a world without `.br` copies (a 500, file in use): upload again. Textures stay single files: JPEG / PNG gain
  nothing from gzip, are shared across chunks (cached once) and load
  through three.js's image loader by URL.

What the export decides (details: gotchas 64-67):
- Areas: `surface` (fades with the terrain when the view is underground),
  `caves`, `endgame`.
- Kinds: `render`, `render-off` (switched off in the file - the endgame's
  props, turned on by Area as sections are entered; kept), `collide`.
  Switched-off primitives and Blocker / Water layer renderers are volumes
  with debug materials - dropped.
- Materials: `_MainTex` + `_Color`; `top` / `topScale` = the Lux shader's
  snow / grass / moss over faces that look up (`_WnAlbedoSmoothness`);
  `cut` (alpha test) for foliage / transparent / Standard-cutout shaders
  only (Lux keeps smoothness in its alpha); `fx` (particles, sheen) -
  skipped by the site.
- `scale` = `_MainTex` tiling when not 1 (cave walls 35-40x, cave ground
  12x - without it one texture spans a 200 m cave piece; 2026-09-28). The
  site keys a texture on index + alpha + scale (`texture(i, alpha, scale)`).
- Faces: solid materials draw front faces only (as Unity culls), cut-outs
  both sides (2026-09-28). Checked offline on box meshes: the turned indices
  + the z mirror leave CCW faces pointing out.

- Cave pieces (`LOD_Cave*`) take their placeholder's scale, not the
  prefab's (`LOD_Cave.SetLOD`; gotcha 69, 2026-10-01); other LOD types keep
  the prefab's.
- **Cutaway underground** (2026-10-01): the cave pieces are closed boulders,
  so a camera in the rock around a cave sees only their outsides. While the
  view is underground (the terrain fades), `World.setCut` clips everything
  between the camera and its target, 4 m short of the target - one clip
  plane on every world material (off = far away, so no shader recompiles).

- **Chunks by the mesh's bounds** (2026-10-01): an instance goes in the
  column of its mesh's world centre; one wider than 250 m in the column's
  `_L` chunk; every chunk carries `bb` (where its instances reach) and the
  site loads by it. Before, the cave grounds, the mountains and the
  sinkhole (origin 0,0,0, world-space vertices) all sat in the centre
  chunks - Cave 6's floor never loaded (gotcha 70).
- **Dropped** (2026-10-01): switched-off renderers with no material /
  `Default-Material` / `lambert2` (whole-map build leftovers:
  `navmesh_patch`, `cliff_COMBINED*`, `treesExport*`, `rocksExport*` - ~400k
  triangles), and the black `CaveN_Blocking` shells round each cave system
  (they hide the void past a cave's openings in game; on a map they hide
  the cave).
- **Under the terrain = caves** (2026-10-01): a "surface" instance whose
  whole mesh is 2 m+ under the terrain where it stands (the site's own
  `wwwroot/terrain` heights) is filed with the caves - Cave 6's wood panels
  (root `CaveWoodplanks`, layer treeMid) faded away with the surface before.
- **Greebles** (2026-10-01, v0.24.174-176): `call
  static:ForestOverlay.Game.WorldDump Greebles surface` on the surface and
  `... Greebles caves` in any cave (all 16 cave prop scenes load together;
  the surface's `MainSceneGreebles` unloads in caves) -> `world/greebles-
  <name>.txt`; the export reads every `greebles-*.txt` (duplicates once).
  ~44k placed (debris, flowers, corals, Cave 6's body piles, stalactites,
  the sticks round trees) + their LOD loaders (cave spikes, ferns, bushes);
  each zone as on a first visit (author: "one visit's set is fine"). Not
  placeable: the player's GreebleLayer sticks / small rocks (random per
  spawn - game-notes *Greebles*). Needed again after a game update only.
- Dropped too: `VRTreeRing` (the VR mode's black ring round trunks); the AFS
  tree shaders' `_Color` is ignored (0,0,0 on pines / fig trees - black
  trees on the site).
- **The endgame's area members** (2026-10-01, v0.24.182): every endgame
  renderer is switched off in the scene file; entering an area runs its
  `AreaMembers.TurnOnMembers`, which switches on exactly its `_renderers`
  list. A switched-off primitive (Cube / Quad / Plane ...) used to be
  dropped as a debug volume - the lab's office floors, ceiling tiles,
  concrete cubes, door signs, whiteboard drawings, bloody footprints went
  with it (~250; "the lab looks sparse"). Now one an area lists is kept
  (`area-members.txt`); a rock-textured blocker cube in the same section
  stays off in game and out of the export. Measured over the bridge: each
  of the 24 areas entered in turn (`call Sections/<area> Area.OnEnter
  null` - entering one leaves the last), its renderers dumped and diffed
  against the export: what is left is props that physics moved (0.1-0.3
  m), skinned meshes and the pickups' glints.
- **Glass** (2026-10-01): a Standard material in Fade / Transparent mode
  (`_Mode` 2 / 3) or a legacy transparent shader is `glass` (opacity = the
  colour's alpha, drawn see-through, both sides) - lab windows, glass
  walls, cabinet doors; with a texture full of holes it is a cut-out
  instead (grills, dirt decals).
- Missing so far: skinned meshes (Timmy, the dead girl, the artifact's
  door). The site has no lighting, so the lab reads white where the game
  is dark - its textures are right (checked).

**Terrain, sea and water in 3D (2026-10-01, `map3d.js` / `world3d.js`):**
- The island mesh is every 2nd height sample on desktop (~7 m), every 4th
  on phones; a full-resolution **detail patch** sits round the runs and,
  once the orbit's centre settles close outside it, follows the centre
  (`lookRegion`). Its coverage test is cut to the map (gotcha 74 - it
  looped at the coast before). The island's 4096 px photo is made on a
  layer change only (`islandTexture`); a new patch starts from the
  island's photo, then its finer tiles (`detailTexture`).
- **The sea plane** (one plane at sea level, 41.5) is drawn only where the
  water is open to the map's edge - the photo bake's flood fill
  (`seaMask`, a mask texture from the heights); it used to fill every pit
  below sea level inland (gotcha 75). Outside the map: sea everywhere.
- **Lakes** are the game's own models: `The Forest/Water` surfaces (drawn
  as dark water) over a black `LakeFake` plane. The capture never shows
  them (like the ocean), so in 3D these models are the only water. A
  surface chunk's lake is clipped to where the terrain's heights are
  below it (`groundClip`: the models overhang the shore); cave lakes are
  not clipped. A lake counts as the surface's by its material, not its
  chunk (`World.surfaceWater`, 2026-10-03): the middle's `BigLake_v2`, a
  stream and the GeeseLakes (+ their `LakeFake` beds) are filed as caves
  (gotcha 70) and were drawn unclipped and, underground, as a solid blue
  sheet over the cave view; now clipped and faded with the surface. The
  sinkhole's pool stays with its floor (not faded). Checked headless
  (`site-look.py eval`, KEEPRUNS=1, under BigLake) before / after.
- The Water button (a `-dry` layer hid the sea and the lakes) went with the
  redesign (T-1289): the water is always drawn.
- **South at the top** (author, 2026-10-01): 2D draws turned 180 degrees
  (`map.js` `UP`, `toScreen` / `fromScreen` / `blit`), the 3D fit looks
  from the north (`yaw` pi).
- **The terrain's holes** (`terrainHoles`, a5a0077): height-0 samples away
  from the open sea - the sinkhole only (the game draws no terrain there;
  its floor, cliffs and water are models down to y -304). No terrain
  triangle uses them, and `setGround` gives them no ground (the lake clip
  keeps the sinkhole's water).
- **Moved objects**: the yacht is not where the scene file keeps it (the
  game moves it at run time): `call static:ForestOverlay.Game.WorldDump
  Placed yacht yachtWobblePrefab(Clone)` (v0.24.181, any time in game) ->
  `world/placed-yacht.txt`, read by the export; the scene's `Yacht` root
  is skipped (`MOVED_ROOTS`). Its hull is untextured in the game too
  (`BoatHull deferred`, a colour only).

**Looking at a spot on the local site** (gotcha 68 - do it before calling a
render fix done): `python scripts/site-look.py <scenario>` does all of
the below (its docstring lists the scenarios: edge / pan rebuild counts,
lake clip on / off, Models off, layer-hiding JS, raycast-ready eval).
With `forest-site` taken by another session (port 5080 serves *its*
copy): preview `forest-site-alt` (5081, this checkout's wwwroot, data in
the temp folder - copy `site/ForestSite/bin/Debug/net10.0/data/world`
into it, server stopped, for the current world) and `SITE=http://localhost:5081`.
By hand: preview `forest-site`, upload the world locally
(`FOREST_SITE_ADMIN_TOKEN=local-admin python scripts/aerial-upload.py
--world http://localhost:5080`; the photo tiles the same way without
`--world` - both are in the local site's data since 2026-10-01; an
underground spot fades the terrain: `forest3d.setRuns([], true)`), open
any spot, 3D, then in the page
`window.forest3d.lookFrom(x, y, z, yaw, pitch, dist)` (Unity coordinates,
yaw 0 = north, pitch down) - the game camera's `Transform.position` /
`eulerAngles` from the bridge give the same view as a `shot`. The game's
vertical FOV is 95 at 16:10, the site's 55 over a wider canvas - close
enough to compare shapes; for a like-for-like look set the site's
`forest3d.camera.fov = 95; forest3d.camera.near = 0.2;
forest3d.camera.updateProjectionMatrix()` first. Headless (the in-app pane pauses rendering when
hidden): `pip install playwright`, Edge via `channel="msedge"` - open a spot,
click 3D, `lookFrom`, wait for no chunk `loading`, page screenshot clipped to
`forest3d.canvas`. A second local site beside another session's (port 5081,
own build output and data): `.claude/launch.json` `forest-site-alt`.
**In a cloud session** (2026-10-02): `apt-get install dotnet-sdk-10.0`
(after `apt-get update`), restore with nuget.org only (BepInEx's feed is
blocked; the site does not need it: a `nuget.config` with `<clear />` +
nuget.org, `dotnet restore site/ForestSite.Tests --configfile <it>`), run
`dotnet <build>/ForestSite.dll --urls http://localhost:5080` from
`site/ForestSite` with `FOREST_ADMIN_TOKEN=local-admin
FOREST_DATA=<folder>`; Playwright's Chromium is pre-installed
(`/opt/pw-browsers`, software GL - `site-measure.py` finds it); the live
world downloads in ~20 s (`world.json`, then every file it lists with its
`?v=<build>`; Cloudflare refuses Python's default User-Agent) - put it
in a `site/world-*/` folder (git-ignored; never commit a world export).

Measured (the Labskip spot's 3D view, its own fit): live 2026-10-01 604
world requests (458 textures, 55 packs, 90 chunks) for 38 MB; live
2026-10-02 with texture packs (only the variant the page reads - both had
fetched 17.4 MB of textures for 10.4 used) 188 for 38.6 MB, reproduced
exactly on a local site; version 3 (local) 60 for 41.9 MB. Tool:
`scripts/site-measure.py` - `seed` copies a live spot and its runners' best
runs to a local site (the same 3D fit), `view` counts a view's requests /
bytes / triangles / draw calls / frame time and shoots it (desktop, phone,
narrow; `NOFAR`, `DELAY`).

**The 3D view's look depends on load order** (2026-10-02, found while
comparing): on the old (version 2) site, holding back random world files
flips some maple leaves near the tree spot between two looks, 1.32x
brighter or not (8.5% of a phone shot), with the same data. Every model's
InstancedMesh sits at the origin, so three.js's sort falls back to creation
order - the order chunks happened to arrive. Not the transparent pass
(only the lakes are transparent there) and no duplicate instances there;
cause not found. Compare shots taken the same way (single views; a second
view after a first loads in a different order), and when a diff flips, test
the old build with `DELAY` first (gotcha 83). **Gone in the current world**
(2026-10-03, version 3 + far copies + culling): the tree spot at ground
level (phone with touch, and 375 px without) and a desktop view from 100 m
up, each with no delay and three `DELAY` seeds (60% of `b/*` held back):
the draw order differed every time (`world.group.children`), the pictures
did not (largest pixel difference 2 / 255). Closed; the gotcha stands.

**The Elevator Boost end** (2026-10-02, headless vs a game `shot`): the
end box (-456, 707, -1969) sits inside the overlook room, an endgame
section only drawn in game once you arrive (a `tp` there shows a cliff);
the site draws the room. Past the terrain's south edge the mountains are
models (chunks to z -2931) and are there, but up close they are smooth
grey (TEX_MAX 256) with no snow on their tops, where the game shows
detailed rock with snow - not looked into further.

Author's notes (2026-10-02, live site): view-cone culling "fine"; in a
cave, *Follow*'s camera sat inside the rock and a wall covered part of the
view - **fixed 2026-10-02**: `World3D.firstHit` finds the first solid rock /
prop face (no cut-outs, front faces only) on the line ghost -> camera, and
Follow pulls the camera 0.4 m in front of it at once (eases back out;
closer than 4 m it aims lower so the ghost stays on screen). Not the collision meshes (never fetched) but the drawn ones, by
instance sphere, then triangles in groups of 32 with a box each (made once
per mesh): ~0.2 ms a test (all triangles: ~13 ms). The cut plane alone
left the 4 m in front of the ghost. Checked headless on 1st logboost's runs
(live API proxied to a local site): a clear passage instead of sliced
rock; seen by the author 2026-10-03 ("works great now"). **Since T-1182
(2026-12-22) Follow never moves by itself**: it keeps the viewer's angle and
zoom, centred on the ghost, and the same wall test cuts the world away in front of
the wall (`setCut`'s `wall`) instead of pulling the camera in. Caves not drawn on the 2D map:
**fixed 2026-10-02** (*Caves on the 2D map* below); the photo map's
"overlook's shadow" with no overlook: **fixed and recaptured
(v0.24.221-222)** (*The photo map*, step 1); the south
mountains' 3D textures: **fixed 2026-10-03** - their maps kept at 1024 px
(`BIG_MATERIALS`) and the Standard shader's detail albedo (`_DETAIL_MULX2`,
116 materials: "detail" + "detailScale") multiplied in (`detailLayer`, x4.59
in linear light). Same day: 19 lab textures (the overlook, the boss room)
were solid black - Pillow's RGBA resize premultiplies by the alpha, where
Standard textures keep smoothness (0); colour and alpha now shrink apart
(gotcha 88). Live world build 1790991223; seen by the author
2026-10-03 (fixed).

Open: the web replay as fast
as possible (author, 2026-10-02) - **started**: the 3D view draws at one
pixel per CSS pixel with no antialiasing (the *Detail* button that drew
sharper went with the redesign, T-1289) - more can join it (texture size, draw
distance); pickups spawned at run time and the player's random sticks / rocks are missing. The photo map's `aerial.json` is still read once per page
(map.js): a tab open across an aerial upload gets 404 tiles (holes) until
a reload.

## Caves on the 2D map (2026-10-02)

While the map is underground (every ghost 3 m+ under the terrain), map.js
draws `wwwroot/terrain/caves.webp` over the faded ground: the caves' and
the endgame's floors from above, coloured by height (pale = higher), slope
shaded, walls a dark edge. `python scripts/cave-bake.py` bakes it (~45 s)
from the 3D world's **collision** meshes (`site/world-v3`, areas caves +
endgame; 14.2M triangles) at 1 px a metre: lossy WebP, 0.44 MB (PNG 3.8
MB); `caves.json` holds the bounds and `build` (its `?v=`). Re-bake after a
new world export. What makes a floor (all in the script's docstring):
an up-facing face whose next face above is a down-facing one 2 m+ up -
the collision pieces are open surfaces stacked over each other; then
**walkable regions**: each pixel's 4 highest floors, neighbours within
1 m of height joined, regions under 300 m2 dropped. Without that step the
plan was 1.6 km2 of wide blobs: the pieces overlap and leave air slivers
(a 2.4 m gap just under the surface) that pass the floor test and, being
highest, hid the real floor - 1.06 km2 of passages after. Checked: the
Cave 6 test spot (1283.9, -70.6, 612.9) is on a drawn floor; the Labskip
route runs over the lab's floors; a few sampled floors visited over the
bridge were in caves (a `tp` into an unloaded cave shows sky - judge by
the walls, not the background). Headless shots only (Edge via
Playwright); seen by the author 2026-10-03 ("a little bit hard to read but it's fine"). Some pieces sit kilometres off the
map (x -17840): the bake keeps |x|, |z| <= 2500.

## Spot categories, owners deleting spots, Discord PB posts (2026-10-04)

From docs/backlog.md (*Site: spots*, *Discord webhooks*). Site + a small
plugin change (Practice's Share row).

- **Categories** are the segment's own `category` (the Practice editor's
  Category field - a simple field, the runner's choice). The owner's next
  upload carries a change (a finished run, or Runs tab -> *Upload this
  spot's saved runs*). PRACTICE groups the spots by it (upper / lower case
  the same); the
  plugin's defaults (`My spots`, `Segments`, `Spots`, empty) group as
  *Other*, last. Admin-set
  categories: not built (later, if asked).
- **PRACTICE and the search** (`practice.js`, T-1311; mock
  `docs/mocks/T-0961-site.html`): one table, a band per group, BEST / BY / PB
  (`/api/me/best`, signed in only); a spot with no start / end has the tag
  TELEPORT (`timed` false). `listSearch(own)` puts the one search box over a
  list page's own table: results in a RUNS band (`runRows()` in `home.js`)
  and a PRACTICE band, the text in the address (`?q=`). Letters together
  first, then the tool's matching (`src/Data/FuzzyFind.cs`, copied in
  `findLetters`: change both), then spots found by their group's name.
- **A runner deleting their own spot**: the site has no browser login -
  a runner is their upload token (`/api/register`, kept by the plugin), so
  the delete goes through the game. `DELETE /api/spots/<id>` with
  `Authorization: Bearer <token>` (`Runs.DeleteOwnSpot`, rate limit
  `upload`): the spot goes with all its runs when every route's `owner` is
  this runner (the first uploader, on any of their linked installs) and **no other runner has runs on it**
  (409 - their times are not the owner's to delete; an admin can);
  community spots 403, unknown 404, a bad / banned token 401. Each call is
  in /admin's Activity as `runner <id>`. In game: Practice > ONLINE,
  **DELETE ONLINE** on the picked spot (T-1321), or LOCAL > EDIT, the *On the
  site* tick off; both ask once (`SiteProtocol.DeleteSpotMessage` is the
  answer; `RunUploadModule.DeleteFromSite` holds the sends and drops the spot's
  queued upload files once it is gone). The spot returns with the owner's next upload on it (uploads are
  automatic) - the message says so. Practice's own **Delete** never
  touches the site (author, 2026-10-09, T-0265): the owner can add the
  spot back from Import -> Website spots (as their own, same id) and
  upload changes over it. The spot page tells a runner where the
  button is. A browser-side delete would need a login (e.g. a one-time
  link the game opens) - not built.
- **Discord PB posts** (`PbWebhook.cs`): each kind's webhook is set on
  /admin's **PB posts** tab (next items; T-0294) - community spots and
  run spots apart; one left empty falls back to `FOREST_DISCORD_WEBHOOK`
  (env or appsettings, on the VPS in `/opt/forest-site/.env`,
  site/deploy/README.md *Day to day*); both empty = off, nothing logged
  per upload. **Only for a runner who switched posts on** (T-0479: the
  game's Settings > Network > *Post my personal bests to Discord*, off
  by default; the upload comes as `POST /api/runs?discord=1`, without it
  nothing is posted). When an upload adds a run that is the runner's new best on a **community route**
  or on a **run spot** (`run = ` names a *published* category - none yet),
  one **Discord embed** is queued (`PbNews.Embed`; T-0232, author
  2026-10-10: "more informative, modern", not a copy of the KSF post):
  the `content` line (the notification text: "<spot> WR: <runner> <time>"
  when the time is #1 of 2+ runners, "<spot> first run: ..." for a first
  run, else "<spot> PB: ..."), then the embed: author line "<runner> ·
  new PB" (or "· first run"), the title = the spot (linking
  `/spot/<id>/<route>?run=<run id>`, the viewer focuses that run - the
  replay a post can reach for now), the time in bold and "**0.512** faster
  than 1:02.857" (or "Their first run here"), inline fields *Category*
  (only a real label: not My spots / Segments / Spots / Community / empty),
  *Rank* ("#2 of 5 runners", only with 2+ runners; flagged and hidden runs
  left out) and, with other runners, *Next best* ("1:01.500 (+2.500)" for a
  #1) or *Spot record* ("19.000 (you: +1.000)") - never another runner's
  name - a timestamp, and a footer naming the kind with its own bar colour
  (T-0285..T-0288): *Run category* (green, a published run category),
  *Community spot* (blue) or *Runner's spot* (amber; the author line also
  says "on a runner's spot"). A first run posts as before (author
  2026-10-10). No replay inside the post (nice-to-have only). Not posted: a runner's own practice spot (anyone
  can make one - a spam path; the owner can switch those on, next item),
  a run under review (flagged), a re-upload of a run already there, a
  slower run. Names are markdown-escaped (title, fields) and the
  post sets `allowed_mentions: none` (no @everyone). Sending: a queue of
  20, one post at a time 2 s apart, at most 30 an hour, one retry after a
  429's retry-after; any failure is logged (`Discord webhook: ...`) and
  dropped - an upload never waits for or fails on it (one sender, so one
  queue and one cap, for community and run spots whatever their
  channels). `FOREST_SITE_URL` changes the link's address (default
  https://forest.deter.cloud). Tests: `ApiTests` *Owner_*, *Webhook_*,
  *PbNews_Decisions*.
- **Community and run spot webhooks** (T-0294; QA 2026-10-10: "separate
  and set in the web panel, not in the server config - like the runner's
  own spot webhook"): the top of the **PB posts** tab has *Community
  spots* and *Run spots*, a webhook URL each (password field with Show,
  the same Discord-only check as below; `communityWebhook` /
  `runSpotsWebhook` in `pb_settings`). A run spot's PB (a spot whose `run
  = ` names a published category - the *Run category* footer) goes to the
  run spots' webhook, a community spot's to the community one; an empty
  one says under it where its posts go instead (FOREST_DISCORD_WEBHOOK's
  channel, or off when that is unset too). The env var stays as that
  fallback so the live site kept posting across the deploy - drop it once
  both are set. A PUT that leaves the two keys out keeps them (a page
  open from before the deploy does not clear them); `""` / `null` clears
  one. The startup line says `community spots admin webhook | env
  webhook | off, run spots ...`. Tests: `ApiTests`
  *Webhook_CommunityAndRunSpots_*, *PbNews_Target*.
- **PB posts from runners' spots** (T-0232; author, 2026-10-08: "site
  toggles for runner-spot PB posts, plus a choice of whether they go to
  the same channel as official-run PBs or a separate one"): the owner's
  **PB posts** tab on /admin (`GET / PUT /api/admin/pbposts`, owner only -
  the answer holds a secret; `PbSettings.cs`, one JSON in `pb_settings`
  with a revision, created on startup like `bot_settings`). *Post PBs on
  runners' spots* (off until saved on), then *The same channel as
  community spot PBs* (the community spots' webhook, or
  FOREST_DISCORD_WEBHOOK's when that is empty; T-0294) or *Their own
  channel* (a webhook URL pasted there: only
  `https://[ptb.|canary.]discord[app].com/api[/vN]/webhooks/<id>/<token>`
  is accepted, so the site still posts to no other host; a password field
  with Show; kept while off or on the same channel). A runner's spot is
  any route that is neither a community route nor a run spot. The same
  rules as above (new PB, not flagged, not a re-upload, the same line and
  link); `PbPosts` routes each PB (`PbNews.Target`) and runners' spots have
  **their own sender** - their own queue, 30 an hour and 5 a runner an hour
  - so they never crowd out a community / run spot post, even in one
  channel. Applies to the next PB, no restart. Saved with the Bot tab's
  unsaved-changes bar (Reset, leaving refused). The startup line ends
  `runners' spots off | same channel | own channel`; a failed post logs
  `Discord webhook (runners' spots): ...` - the sender's name, never its
  URL. Tests: `ApiTests` *Webhook_RunnerSpots_*, *PbPostsSettings_*,
  *Webhook_Sender_* (a fake `HttpMessageHandler` as Discord - the senders'
  `Http` and `Gap` are settable for that), *PbNews_Target*,
  *Webhook_RankAndGapAgainstOtherRunners*. A runner's-spot PB is marked
  apart in either channel setup (author 2026-10-10). The wording of the
  embed is not settled - tasks/notes/T-0232.md *Words for the author*.

## Official runs (2026-10-10, T-0223)

A QA request: runs in the official categories listed on the site so
anyone can watch them. The author (2026-10-08): **only once a category is
published** (the moderators publish on /admin; every live category is a
draft today, so the live site shows nothing yet), and **in their own
section**, apart from the runners' spots.

- **Creative is one of the difficulties** (T-2810, author 2026-12-30): the
  category form has one **Difficulty** select and no Creative row. Its
  choices are every meaning the stored pair (`difficulty`, `creative`) can
  have: Any, Peaceful, Normal, Hard, Creative (`any` + `yes`), Normal or
  Hard, Peaceful or Creative (`peaceful` + `any`), "Peaceful, Normal or
  Hard" (`any` + `no`); `category.js` `GAME_CHOICES` / `gameChoice()`. A
  Creative game reads Peaceful, so "Creative as well" exists only where
  Peaceful is allowed. A select left alone saves the pair it had; a pair no
  game matches (Creative on Normal / Hard) is its own marked choice. The
  rules band's Difficulty row uses the same words (`gameWords()`). The
  format and the judging are unchanged.
- **The category form shows what applies** (T-2168, T-2811; author
  2026-12-30: the page was overloaded with text): a row per setting, no
  paragraph hints. *Clock starts* and *Suggested plane spawn* show for a
  new-game start, *Run spot* for a by-hand start, *Start hash* with a run
  spot, *Run must also show* with the plane crash ending. A setting with a
  saved value always shows. The list has no Version column (the version is
  in the form's last line).
  - **Run ends when** is a select of `Categories.Ends` (the end button:
    either / plane crash / shutdown; bathrobe put on; shark killed), never an event's name. A category saved with another event
    keeps it, named by `Categories.EndWords` (as a split is named). The
    view's `endWords` and the board's `endName` are those words.
  - **No row, value kept:** *the difficulty picked first* (`difficulty
    default`; Bathrobe% and Shark% keep `creative`) and every **overlay
    feature that is locked** - official runs start with the run tool alone,
    which holds none of them, so a lock changes nothing. A feature a
    category unlocked or forced (the Manhunt draft: logs, item caps, fast
    building) shows as its own row with its caps. The form writes both
    back as saved.
  - **The rules are not typed.** Under RULES the form draws
    `category.js` `rulesBand()` live: *Time starts* (a new-game start, from
    the clock), *Time ends* (the end in words), *Difficulty*, *Players*,
    *Plane spawn*, *Not allowed*, *Also*. A written line a setting says
    (`ruleKind()`: "Time starts ..." on a new-game start, "Time ends ...",
    a difficulty line, "No Coop" on single player) is not shown; it stays
    saved until that setting is changed in the form, then the setting in
    words takes its place ("Time ends: ..."), because the game's category
    list shows the saved lines. What no
    setting says: three ticks (`RULE_TICKS`: no developer mode, no
    third-party software, no out-of-bounds; a tick is on when a line or a
    banned move says it, off removes those) and the other lines as a list
    with Remove and an *Add a rule* box. Answering a move *Allowed* removes
    the written line that banned it. The public band is the same function.
  - **The game reads the same rules** (T-2813): `/api/categories.txt`
    sends each category with `Categories.RuleLines` as its `rule` lines
    (`AsShown`): "Time starts: ...", "Time ends: ...", "Difficulty: ...",
    "Players: ...", "Required: ...", then the written lines no setting
    covers, a banned move without a line as "No ...". The game's category
    list prints rule lines as they come and adds the ticked moves itself.
    `RuleLines` is the C# twin of `rulesBand()`: change both together
    (`CategoryTests.RuleLines_TheGameIsSentWhatTheSiteShows`). The stored
    category, its version and the admin view keep the written lines.
- **A new-game start** (T-0539): /admin's category form has a **Start**
  field (New game / By hand); New game writes `start = newgame`, By hand
  writes nothing. The report's `newgame = <difficulty> <spawn> <hash>`
  line is judged in `Categories.Judge` whatever the category: the hash
  must be one `RunPreset.AcceptedMechanisms` makes
  (`RunReport.NewGameMechanismUsed()`: the current start, or the one from
  before the plane axe, T-1061, which keeps its green line with a note;
  red: "the start does not
  match its difficulty and spawn", also for an unknown spawn); the
  difficulty is still `GameMismatch`'s. A `start = newgame` category whose
  attempt has no such line is **amber** (an older plugin or a start by
  hand: unproven, not wrong; amber not accepted turns it red as for any
  amber). A draft made from speedrun.com has the
  new-game start already (T-2620, `Categories.ApplyOfficial`; not VR%, which
  the tool can't start yet) and the moves its rules settle
  (T-2805, `SettleMoves`); a draft somebody saved gets them too, but for the
  settings that person changed (T-2809, `SetUpEdited`); Accept takes such a
  move's answer back when speedrun.com drops its rule, and gives it with a
  new one (T-2831). The attempt page's *Start* row shows the difficulty and spawn
  (`Categories.SpawnName` - the marker until T-0596 names them; the one
  place to change).
- **A co-op category's runs** (T-2807; `multiplayer = yes` with the new-game
  start, `CoopRun.Is`): every player's tool sends its own attempt, and the
  report's `team = <word> <players>` line joins them (`Attempts.Teams`). A
  team's run is on the board once as many different runners as were in the
  game have an **accepted** attempt under the word: one row, "A + B", timed by
  the slowest player's attempt (the row's link), a team = the same players in
  any order. The players are the first ones who started under the word, red
  ones too, while the first one's run lasted. The site shows the word to
  nobody: a report and a log are served without it (`WithoutTeamWord`), so a
  stranger's attempt cannot be put under it. The Steam lobby's data has it
  while the game is hosted. Until the team is complete each player sees theirs
  as "to check" in their own list only; a teammate's red or deleted attempt
  keeps the team off. So does a player who left for good: the reports count the
  most players seen at once (`CoopBoard_FourPlayers_...`). One who left and came
  back as a new player (not CONTINUE) completes it with the new attempt. A co-op
  board's names wrap (`.board.teams`), so a phone shows every player; the RUNS
  list cuts them. The RUNS list, the account page's best runs, `/api/official`
  and an attempt's place use the same rows. Red (`Categories.Judge`): not
  started as a co-op run, nobody else
  in the game, more players than the rules' "Limit N players". Red
  (`Attempts.StartEnd`): no `all-ready` event before the end, or a final time
  before the last one's (a later time is only slower).
- **The run's start rule and end** (T-0536): /admin's category form has
  **Clock starts** (On the first input / When the player gets control -> `clock =
  control`; the default writes nothing) and **Run ends when** (a choice in
  words, T-2811; `end-button` writes nothing, another writes `end = event
  <name>`); the category's `difficulty default = <creative |
  peaceful | normal | hard>` (T-0695; empty writes nothing), which
  `Categories.ApplyOfficial` seeds as creative for Bathrobe% and Shark%
  (untouched drafts too). `Categories.Save` refuses a clock that is neither and an end
  that is not a game event the tool records - a zone, an item count, a
  manual end, a name `Data/EventNames.IsKnown` does not know (a typo) -
  with the reason (400, shown under the form; `RunCategory.Refused`).
  `EventNames`, `EndgameEvents` and `BusEvents` are in `site.yml`'s
  `paths:`, so a new event name deploys the site.
  `Categories.View` carries `clock` and `end`. `Attempts.StartEnd` (pure,
  tested; into `Attempts.Overall` as `offRule`, at the log's arrival and
  on every view) makes a **finished** attempt of a `start = newgame`
  category **red** when its `end` line is more than 100 ms after the last
  `event` line of the category's end, or its clock's zero more than 100 ms
  after the category's start (the first `first-input` event line; the
  first step for `clock = control`) or more than 1 s before it - only
  from plugin `Attempts.StartEndSince` on (v0.24.459, the release this
  shipped in: an older plugin is not judged by it), anti-splice codes or
  not. Rules and numbers: docs/run-mode.md *The run's start rule and
  end*. `scripts/site-smoke.py` saves a category with both fields, reads
  them back from `/api/categories.txt` and checks a zone end is refused.

- **The category's spot** (T-0453; author 2026-10-21, T-0414 D2: rejected,
  so the runner sees why): a category that names a spot (`spot = <id>`,
  its official run spot) and is not `start = newgame` judges every
  attempt (finished or not) by `Attempts.SpotRule` (pure, tested; with
  StartEnd into `Overall`'s `offRule` through `Attempts.OffRule`, at the
  log's arrival and on every view): **red**, with the reason on the page
  (the view's `offRule`, every rule broken, drawn in red under the verdict;
  T-0872), when the log's `spot|<id>|<state>` line names another spot, no start
  state, or a state that is not the category's `starthash` - the SHA-256
  of the official run spot's start state, set by an admin (/admin's
  category form, *Start hash*; `RunCategory.StartHash`, a value that is
  not 64 hex digits is refused). A spot category with no `starthash` has
  no official start yet: every attempt is red ("has no official start
  yet"). The site's `routes` (runners' captures and copies, any state)
  never count, and an old 8-digit FNV-1a hash never matches (T-0414 D4).
  Red is never on a board, so the attempt does not count for the category.

- **Which category judges a run** (T-2833, `Categories.Started`): the one
  its **start** named - the start call's, or for an attempt started offline
  the log's own first lines - by id, or by the
  name a category was published under then (else has now, else ever had).
  Only published versions judge: the newest at the start, or the first
  after it. A category published neither then nor now judges only a report
  that names its id and version. A run stands on no board but its judge's
  (one started by name only while the category has that name: I-1681). The report is outside the
  hash chain, so what it says is only compared: a report that leaves its
  category out, or names another one, is judged by the start's rules and
  marked (a `warn` finding, so amber, with the reason on the page). Its
  version counts when it can be true: there at the start and not replaced
  more than a day before it (`OldVersionMs`; a tool's list can be a little
  old). Another version is marked too: online the start's version judges;
  offline, where the start's time is not the site's, the named one still
  does. Version 0 (a tool that had only the run spot's name) is the start's,
  unmarked. A start the site knows no category for (a run by hand) is
  judged by the report's, as before; a different one there is marked.
- **What counts**: a run mode attempt (`attempts`, docs/run-mode.md) whose
  category names a *published* category - by id, or by name as a run
  spot's `run = ` can (`Categories.IsPublished` reads it the same way) -
  that **finished** (`end_reason = finished`, its log in, a timer above 0)
  and whose **verdict is green** (author, 2026-11-17, T-0456; before it,
  anything not red). Resets, title-screen exits and attempts still running
  are not runs. The verdict is the one the attempt page shows
  (`JudgedLog`, cached); the moderators' allow-list (`/admin`, *Allowed
  code*) still clears a report's findings.
- **Amber by hand only**: a moderator approves one amber attempt with
  `POST /api/admin/attempts/<id>/approve` (`DELETE` takes it back;
  `Attempts.Approve`, columns `approved_by`, `approved_ms`). Green needs
  no approval and red cannot have one (409). The attempt's view says
  `approved`. /admin's **Amber runs** tab (T-0484; `GET
  /api/admin/attempts/approvals`, `Attempts.ForApproval`) lists, of the
  newest 200 finished attempts, the amber ones to approve and every
  approved one however old (with who, when, and its verdict if it moved
  since), with Approve / Take back (a second click); an attempt
  `OfficialRefusal` names is left out. Read on that tab only: judging an
  attempt can replay its log.
- **Never listed, whatever the verdict** (`Attempts.OfficialRefusal`, also
  in the attempt's view as `officialRefusal`, and refused for approval):
  an attempt the site gave **no start code** (offline - nothing the server
  saw places it in time, so an invented log is amber at best), or whose
  **final timer is longer than its own real span** (`end_ms`), past
  `TimerOverSpanMs` (1 s) plus the 1 % clock drift - the timer and the
  attempt's clock are read a frame apart. For a green log the real span
  is itself vouched for by `Judge` (the log cannot arrive before the
  attempt could have ended, checkpoints on time). Not checked yet: a
  timer far *below* the span with no `load` lines to explain it (REVIEW.md
  item 1; the timer stands until the first input).
- **The log against itself** (T-0476, `Attempts.Implausibles`, pure,
  `AttemptTests.Implausible_*`): the site's own checks of the log, a third
  part of the verdict beside the receipt and the report. Each finding is
  **amber** with the run's timer at that moment (`Attempts.At`, T-1303; the
  receipt's findings too: its lines are worked out again at each read, the
  stored verdict stands), in `why` (the upload's answer
  too) and in the view's `checks` (`[{realMs, text}]`; the attempt page's
  THE LOG under MODERATOR DETAILS, ok lines when empty; an amber with checks heads
  the page *Needs a look* instead of *Partly checked*). `Overall` counts
  them even for a category without the anti-splice codes, so no client or
  category turns them off; computed from the stored log at every
  judgement, so older attempts get them too.
  - **Splits out of route order**: `split` rows must run 0, 1, 2... (a
    checkpoint skipped by hand still splits its row), each timer at or
    after the one before and none after the final timer.
  - **The final timer**: from any timer reading (the attempt's start at 0,
    each step's and split's timer) to the end it may not count more real
    time than passed, past `TimerOverSpanMs` + the 1 % drift.
  - **The game's clock** (T-0530, `GameClockAhead`): a `step` line may end
    with the game's own clock in ms (`Time.time` since the attempt began,
    less the time the plugin itself sped up: loads, cutscene skip). From
    any step to the last it may not run ahead of the real ms, past the same
    allowance - so a game ~5 % fast shows amber even if a modified plugin
    drops SpeedCheck's flag. A log from plugin 0.24.431 or later whose steps lack
    the column is amber too (`GameClockMissing`); older versions judge as before.
  - **No speed check from positions** (author, 2026-12-01): ziplines,
    out-of-bounds falls and far bomb boosts make a limit unreliable, and
    the risk that matters - a game a few percent fast - moves no faster
    than the game allows; teleport-style speed shows on the required video.
  - At most `ShownPerCheck` (5) lines per check, then one counting the rest.
    `AttemptChain.Replay` keeps the `split` lines (`SplitLines`) for this.
- **Each runner once** (author, 2026-10-10): the runner's fastest accepted
  run is the row; their latest `OfficialRecent` (5) accepted runs and the
  average of those come with it.
- **`GET /api/official`** (`Attempts.Official`, rate limit `read`, no
  sign-in): `[{id, name, count, runs: [{id, runner, runnerName, timerMs,
  at, avgMs, recent: [{id, timerMs, at}]}]}]` per published category in
  name order, `count` = runners listed, runs = the first `OfficialShown`
  (100) fastest; `at` = when the attempt started. While nothing is
  published the answer is `[]`: drafts and hidden categories are never
  named. Judging replays a log, so the answer is kept until a log arrives,
  the allow-list or an approval changes or two minutes pass (at most 2000 finished runs
  read per category). Tested: `AttemptTests.Official_OnlyPublished_...`;
  the smoke checks the empty answer. Index `attempts_category`.
- **`GET /api/attempts/<id>/marks.txt`** (T-0644, `Attempts.MarksText`,
  rate limit `read`, plain text, ETag / 304): the run marks of a finished
  attempt that is green, or amber and approved (the boards' rule, and not
  `OfficialRefusal`) - `forest-marks 1`, then `<event name>|<n>|<timer ms>`
  per mark (`Data/RunMarks`, parsed with the same code). The marks are the
  log's `mark` lines (`AttemptChain`); a log from before them answers the
  header alone. Anything else (unknown, unfinished, red, unapproved amber,
  offline): 404. The parser refuses a line it does not know, so this site
  deploys before the plugin version that writes `mark` lines. Tested:
  `AttemptTests.MarksTxt_...`.
- **The home page, RUNS** (`home.js`, T-1300; mock
  docs/mocks/T-0961-site.html): a table of the published categories -
  record, by, runners, latest run, the signed-in runner's PB with its place
  - each row its board. `GET /api/categories` (`Attempts.CategoryList`)
  gives the lines, each read off the board the category opens on with
  speedrun.com's runs ranked in, so the two never disagree; the latest run
  is any accepted one on that board, not only a best. The page no longer
  reads `/api/official`.
- **The attempt page's route replay** (`attempt.js`): `GET
  /api/attempts/<id>` carries `path` - `[seconds, x, y, z, speed, timer
  seconds]` (the timer -1 while it does not run) per second from the log's
  `step` lines (`Attempts.PathOf`; "-" = a load, skipped; with or without
  the game clock at the line's end; not in `AttemptChain.Replay`, so no
  `src/Data` change) - and the page draws it in `ReplayMap` (replaymap.js)
  on the run's timer. "No route in this run's log" with fewer than two
  positions. The **buildings and markers** on it (T-2327) come after the page stands from
  `GET /api/attempts/<id>/marks` -> `{ events, buildings }`, as `/api/runs/<id>` gives them:
  `Runs.MarksOf` finds the saved run (`runs`) of the same runner, timer (2 ms) whose clock
  started during the attempt (`recorded` is a run's start; 10 s of slack), under the attempt's spot or `newgame-<category>`. Both empty with no such run, or
  one held back or hidden; 404 for an unfinished, private or unknown attempt.
- **The attempt page's splits and place** (T-1303, `Attempts.View`):
  `splits` - `{name, timerMs}` per `split` line; a log's splits have no
  name, so it is the run mark within 50 ms ("Cave 1 exit"), else "" (the
  page says "Split 2"). `board` (a finished run of a published category) -
  `place` (0 = not the runner's best, then `best` is that one), `listed`,
  `compare` (the record, then the signed-in reader's own best: their time at
  each of this run's splits, matched by mark, else by row when both have the
  same number; -1 unknown), last the best segments of the other listed runs,
  and `gold` per row. `rulesEnd` = the end event in words; `timerMs` on moves
  and loads; `categoryId` / `categoryName` (a published category only).

### A category's board (2026-12-11, T-0545 slice 1)

The run file's Runs tab reads it (docs/run-file-boards.md); the site's
board page shows all of it.

- **`GET /api/categories/<id>/board.txt`** (`Attempts.CategoryBoardText`,
  rate limit `read`, no sign-in, ETag / 304 like `categories.txt`): the
  text format of `src/Data/CategoryBoard` (header comment: `board|` line,
  the asking runner's `you|` line, up to 50 `run|` lines: rank, attempt,
  runner, final timer ms, when set, **rank when set**, verdict, the timer
  at each `split` line, name). Query: `view=top|recent|mine`,
  `difficulty=` one of the category's (`RunCategory.NewGameDifficulties`:
  `any` = Peaceful, Normal, Hard; Hard Survival is not a board of its
  own: its runs rank on the Hard board (author, 2026-12-11), and
  `difficulty=HardSurvival` reads as Hard so old links work - the list is
  `RunsBoard.Difficulties(cat)`; none = all of them together; one difficulty = the category's board),
  `runner=` (their `you|` line; the mine view lists their finished runs
  with any verdict). Official's rule for who is listed: green, or amber
  approved by a moderator, never one `OfficialRefusal` names; each runner
  once (top: fastest first, ties share a rank; recent: newest first).
  **Rank when set**: 1 + the other runners' bests set before it that were
  faster (the attempt's start code time). The played difficulty is the
  report's new-game difficulty (it tells Hard Survival apart), else the
  game's; Hard Survival is then ranked as Hard (rank, rank when set, the
  `you` line and the mine view all use the one Hard board). The page's
  difficulty row has no Hard Survival entry. A draft, hidden or unknown category or a difficulty it does not
  have: 404 - drafts are never named. Kept like Official (the same stamp,
  two minutes); the per-attempt cache (`Brief`) now also holds the
  difficulty and split times, so a board never replays a judged log.
- **`GET /api/categories/<id>/board`**: the same as JSON for the page,
  every runner (up to 2000 runs read), with the category's name, its
  difficulties (empty for one) and the suggested spawn's name.
  It differs from `board.txt` in the difficulties (`Attempts.SiteBoard`,
  T-1300): a category that follows a speedrun.com one has one board for all
  it allows, as in game (`RunsBoard.BoardDifficulty`, T-0738), so none is
  offered and a `difficulty=` is dropped; any other keeps a board for each,
  and `difficulty=default` is the one it opens on: the one most runners are
  on, none ahead the category's own default, else Normal (`Creative` too: it has none). Also there:
  `category` (`Categories.View`: the rules), `endName`, `srcUrl` (its board
  on speedrun.com: the address the poll was answered with, kept in
  `speedrun_boards`; before a poll its category page), and with
  `speedrun=1` the recent view ranks speedrun.com's runs in too.
- **`/category/<id>`** (`category.js`, T-1300): RULES opened in place,
  speedrun.com, difficulty (a value with a list on a phone; none for one
  board) and Top times / Recent as words (`?difficulty=`, `?view=recent`),
  the table (#, runner, time, date; own row marked, the record gold; tags
  SRC and Approved; a phone drops the date). RULES (`rulesBand`, for the
  run's page too) sorts the moderators' lines into *Time starts*, *Time
  ends*, *Not allowed* and *Also* in their own words; the category's fields
  fill what no line says. A category's name wraps in the list:
  speedrun.com's differ only at their end. Cut, as the mock has no place
  for them (T-1301): one runner's runs, a tool run's speedrun.com link.
  The page's title names the category only when it is published.
- **The suggested plane spawn**: `spawn = <marker>` on a category
  (`RunCategory.Spawn`, a `PlaneSites` marker; unknown ones dropped),
  edited on /admin's Categories form (*Suggested plane spawn*, the sites
  from `GET /api/admin/categories`' `spawns`), served in `board.txt`.
- **speedrun.com's verified runs on the boards (T-0639)**
  (`SpeedrunRuns.cs`): a minute after start, then every 6 h (not per
  request; `FOREST_SRC_SYNC=off` stops it, as for the category sync), the
  site reads `GET /api/v1/leaderboards/<game>/category/<cat>?embed=players
  &top=1000[&var-<variable>=<value>]` for each published category with a
  `src =` source (`<cat>` or `<cat>/<value>`; the variable id comes from one
  `categories?embed=variables` read) and replaces that category's rows in
  `speedrun_runs` (run id, category, players as JSON `{id, name}` - id `""`
  for a guest -, time ms, date, weblink). Only `verified` runs; a failed
  read is logged and keeps the stored rows; a source speedrun.com no longer
  lists has its rows cleared (an empty list is a failed read and clears
  nothing); a category whose `src =` source is removed ranks none in. The API shape in the code and
  tests is from speedrun.com's docs, not a recorded response (the build
  container cannot reach speedrun.com): the first live poll is the proof.
  The pure `SpeedrunRuns.Merge` ranks them in with the tool bests: one row
  per runner, **their fastest verified time** (slice 2, mock rev 3;
  decisions.md *speedrun.com rows on a board*). A speedrun.com account is
  its runner through T-0653's links (`Store.RunnerOfSrc`: the latest link
  of a runner not banned; linked from two accounts, the faster account
  decides). For a linked runner: their best speedrun.com run *is* their tool
  run (`SameRun`: equal to the precision the time was typed in on
  speedrun.com - whole seconds, tenths, hundredths or ms, read from the
  stored value - within one such unit; speedrun.com has no tool run id,
  since submission from the tool is not built) -> the tool row with the
  link; the speedrun.com time is faster -> a speedrun.com row ranked by it,
  with the tool run attached (`tool`), never mixed in; the tool run is
  faster -> a plain tool row, no link. The row takes speedrun.com's name.
  Unlinked runners stay apart; a guest is a row by name; a run with several
  players is a row for each, but a co-op category's board has a row per team
  (`MergeTeams`). Rows from speedrun.com carry the final time only (no
  replay, verdict or splits). **Opt-in** `speedrun=1`, on the top view of
  a board holding the whole category only (no difficulty picked, or a
  category with one difficulty: speedrun.com's runs carry no difficulty):
  `GET /api/categories/<id>/board?speedrun=1` returns the merged rows
  (`source` `tool` / `speedrun.com`, `srcUrl`, `srcRun`, `tool {id,
  timerMs, at}`); `board.txt?speedrun=1` adds `src|`, `tool|` and `link|`
  lines (format in `src/Data/CategoryBoard.cs`; the run file asks for them,
  an older one does not and would skip the lines). Without it nothing
  changes. **/category/<id>** asks for them: a speedrun.com row's name
  links to its speedrun.com page with a grey SRC tag and a "Best with the
  tool <time>" line linking the attempt. Only `https://(www.)speedrun.com/`
  links are followed (site and game).
- Tested: `CategoryBoardTests` (format), `AttemptTests.CategoryBoard_*`
  (board rules, HTTP, 304, drafts); the smoke publishes a category after
  its API checks and opens its page.

## Compare: two YouTube runs side by side (2026-10-04)

maks's request (QA `1554074251831672943`, with a retiming tool's panel as
the picture): a separate tab, one run's YouTube link on each side, each
run's real start and end frame set by hand, every segment timed, the two
played next to each other. Site only, no plugin change.

- **`/compare`** (`wwwroot/compare.js`; redrawn as a retiming tool first,
  author 2026-12-22, T-1480, mock `docs/mocks/T-0961-site.html`): per side a
  runner's name, a link (youtube.com/watch, youtu.be, /shorts/, /live/,
  /embed/ or a bare id, read as soon as it is whole; a link's `t=` opens
  there), the frame on screen, -10 / -1 / +1 / +10 frames, *Set* / *Go* for
  Start and End, *Split here* (fills the next empty split), the frame rate
  (60 / 50 / 30 / 25 / 24; an address may hold any other). The table: a row
  per split + End, each side's time since the start (a click shows that
  moment) over its segment, the deltas B - A (green = B faster, red = slower;
  a split earlier than the one above is red). Setting a rate or a point goes
  through `setRate` / `setPoint` alone: the place for T-1279's reading of
  the video's picture. Nothing of that shows on the page.
- **The bar plays both.** Its clock is run time: the first video's, from its
  Start. *From start* / a split puts both there and lines them up there; until
  every video has a start the two keep the offset the viewer gave them. One
  video alone uses the same bar. It stops at the later End. Keys: space / `k`,
  left / right 1 s (Shift 10 s, as `j` / `l`), `,` / `.` a frame (Shift ten).
- **Keeping the two together: `PairSync`, by waiting only** (T-1279's
  prototype; the old page's re-seeks set the two chasing each other). While
  playing, nothing is ever sought: the side ahead by 60 ms pauses until the
  other is nearly there (holds in quick succession loosen that up to 200 ms,
  so uneven players do not stutter). Lining up (a skip, a split, the bar) pauses both,
  seeks, waits until neither buffers for 0.3 s, then starts both. A pause in
  a video's own controls pauses both; a jump there stops both (PLAY lines
  them up again). Once paused, each video is put on the frame its number says:
  a hidden page's picture was 8 to 12 frames older after a plain pause (seen on
  the PC with YouTube, T-1353), and *Set* would note a frame not on screen.
  A seek within the frame already shown draws nothing in a hidden page (7 to 25
  frames off on the PC, 27 Dec), so when the page shows again while paused, each
  paused video goes one frame off and back to the same time (its number never
  moves; a step or PLAY meanwhile wins), one stopped in its own controls too.
  Of the plain pause: not one stopped in its own controls, nor one that ended. The holds that keep
  the two together never do this. SYNCING shows on a wait over a second. A video refused or not answering
  leaves the other one usable. It runs on a 50 ms
  timer, not rAF: a hidden tab stops frames. Measured on simulated players
  (3 minutes, five networks): 0 seeks, 30 to 54 ms apart, against up to 5.5
  seeks and 41 to 84 ms before. `site-smoke.py` plays two stand-in videos
  (`compare-player.html`), one stalling, and fails on any seek while playing.
- **Frame-exact like the retiming tools:** the frame at time t is
  floor(t x fps); a point counts from its frame's start and keeps the time it
  was set at, so changing the rate and back loses nothing. A step / *Go*
  seeks to the middle of the frame. The address holds milliseconds, so
  reading one back allows 0.6 ms (before T-1480 some points came back a
  frame early).
- **The address is the comparison; nothing is stored** (no new write
  endpoint, nothing to moderate): `?a=<id>~<fps>~<start ms>~<end ms>~<split
  ms>...&b=...&n=<name>|<name>&an=<runner>&bn=<runner>`, rewritten as you
  edit (`history.replaceState`), *Copy link* copies it. The server answers
  `/compare` with a fixed link preview (`Program.cs`).
- **Players:** `www.youtube-nocookie.com/embed/<id>?enablejsapi=1&origin=...`
  driven by the IFrame API's own postMessage protocol (`listening`, then
  `command` seekTo / playVideo / pauseVideo / setPlaybackRate / mute;
  `infoDelivery` brings currentTime about 4 times a second, interpolated
  between). **No YouTube script on the page**: the CSP gains only
  `frame-src https://www.youtube-nocookie.com`; `script-src 'self'` stands
  (test `Compare_PageWithPreviewAndYouTubeFrameOnly`). A loaded video
  is played muted and paused on its first frame (a cued video shows no
  frame), then put back on the exact one. A refused video says why in its
  own box with a link to YouTube; a bad link and a player that never answers
  (an extension blocking the frame) show under the link.
- **Not built (ideas, if runners ask):** a run on the site carrying its
  video (the owner sets the link from the game - a runner is their upload
  token, so a Runs tab text field + `POST /api/runs/<id>/video` checked
  like `DELETE /api/spots/<id>`), then *Compare videos* from a spot's board
  prefilled with the split names and each run's start from its splits; the
  run-mode attempt page beside its video (the run code ties the two); short
  links stored on the server (a write endpoint to rate-limit and moderate).

## Buildings and interaction markers on the maps (2026-10-04)

The spot page's 2D and 3D maps (and since T-2327 a run's own page) draw the **focused run's** structures and
interactions (the plugin's replay tracks, docs/run-audit-and-replays.md
part 2) - that run only, and only while its line is on the map, to keep
it readable; nothing when it has none. `/api/runs/<id>` serves
`events: [t, kind, label, x, y, z, group]` (group: `RunAudit.Group`, the
colour) and `buildings: [t, state, kind, x, y, z, yaw, sx, sy, sz, cx,
cy, cz, rx, rz, until]` (`Runs.BuildingsJson`: Unity Euler angles, the
box's size and centre in the structure's own frame, grown to its logs in an older run (`BuildingBox.Cover`), `until` = when a
placed blueprint is finished - the in-game `ReplayMarks.Until`: the
nearest of its kind within 1.5 m, any kind at the very same spot, 8 m for a
wall that has only its box - else null); the extras were appended, so
older readers' indices hold (`ApiTests` *Upload_ThenBoardShowsEachRunnersBest*).
- **2D** (`map.js`): a building is a footprint turned by its yaw (tilt
  left out from above), from its time on: a blueprint pale blue and
  dashed until finished, a finished one orange and filled; at least 5 px.
  An interaction is a diamond on the line in its group's colour (the
  in-game replay's, `Game/ReplayDraw.GroupColour`), full behind the scrub
  time, faded ahead. Hover (mouse) shows a label (`.maptip`, "11.0 s ·
  Enemy killed: Cannibal", "Log Cabin (blueprint) · built at 13.5 s");
  a click / tap pins it and moves the clock to its time; a tap elsewhere
  clears it. Markers win over buildings when both are under the pointer.
- **3D** (`map3d.js`): buildings as wireframe boxes with the full
  rotation (Unity's ZXY Euler through the view's -z mirror = three's
  `YXZ` with x and y negated), a finished one with a faint fill; markers
  one `THREE.Points` (a diamond shader, fixed pixel size, not depth
  tested - as the ghosts), hover / tap as in 2D (the label placed by
  projecting the marker each render).
- Always shown (the Buildings / Markers switches went with the redesign,
  T-1289: one map for everyone).
- Checked on a local copy with a test run (`b|` / `e|` lines): desktop and
  375 px, 2D and 3D, hover, tap, switches, hiding the run's line; no
  console error or CSP report. Not seen with a real run from the game yet.
- **Testing locally:** the `forest-site` preview runs the main checkout's
  `site/ForestSite` (launch.json's relative path), not a worktree's: from a
  worktree build to a scratch folder and run it on another port from the
  worktree's `site/ForestSite` (`FOREST_DATA` a scratch folder), then
  `preview_start` with its URL. A test run: register a runner, post a
  `.foseg` whose `[attempt]` has the server's route (the first refusal
  names it: "the segment is <route>").

## Item list (2026-10-02)

`wwwroot/items.json`: the game's 231 items (`ItemDatabase` id + name) and
each one's carry cap from `Inventory.GetMaxAmountOf` in Slot 1 (-1 = not
an inventory item). /admin's category editor picks item caps from it
(`itemCapsPicker` in admin.js: type part of a name, arrows / Enter or a
click add it at the game's cap, Remove per row; no free text, Log left
out - it has the log cap; a saved name not in the list shows "not a game
item"). The author asked for it in place of a text box (2026-10-02:
"autofills the names so they can't be mistakenly typed"). To refresh it
after a game update: over the bridge read
`BepInEx_Manager OverlayPlugin._host._modules[inventory].Ctx.Inventory._catalog[i].Id`
/ `.Name` for i < `_catalog.Count`, and `call
static:TheForest.Utils.LocalPlayer Inventory.GetMaxAmountOf <id>` per id
(a `-f` script, ~2 s). The local site stamps `?v=` once at startup:
restart it after editing a wwwroot file, or the page keeps the old one.

## Live sessions (2026-11-28, T-0488)

The relay between the author's test bridge (tools/BridgeMcp) and a
runner's game that asked for it (the plugin's live connection, T-0490;
docs/bridge.md *Live sessions*). `LiveSessions.cs`, **in memory**:
nothing from a runner's game is written to disk, and a restart of the
site ends every session (the game then gets 403 and stops).

- **The game** (no runner token - a broken upload registration must not
  stop a runner asking for help): `POST /api/live/open` -> `{code, secret,
  idle}`. The 6-character code (no 0/O/1/I) is what the runner sends the
  author; the 48-hex secret is the game's `Authorization: Bearer` for
  `GET /api/live/in` (the lines waiting, taken), `POST /api/live/out`
  (output appended, 256 KB a post), `POST /api/live/file?name=` (a PNG,
  4 MB, name `[A-Za-z0-9_-]{1,64}`) and `POST /api/live/close`. A wrong
  secret is 403, a closed session 410.
- **The author** (the owner's `X-Admin-Token` only: the runner agreed to the owner, a named admin gets 403; the admin log keeps `/live/*`, never the code): `GET /api/admin/live`
  (the sessions), `POST .../live/{code}/send` (lines; 413 past 64 KB
  waiting), `GET .../live/{code}/out?after=<byte offset>&wait=<s>` (a
  long poll up to 15 s, answered as soon as output arrives - the admin
  limit is 120/min, so poll this way, not several times a second; headers
  `X-Live-Offset`, `X-Live-State: open|closed`, `X-Live-Trimmed: 1`),
  `GET .../live/{code}/file/{name}`, `POST .../live/{code}/close`. The
  code alone is nothing without the token.
- **Ends:** the runner's Stop, the author's close, 30 min with no line
  sent, the game not polling for 2 min, 4 h in all; a closed session's
  output stays readable 10 min, then the code is gone.
- **Caps:** 1 MB of output kept (the oldest half dropped at a line, the
  offset keeps counting), 20 pictures a session and 200 MB of pictures
  in all (the oldest go), 50 sessions open, one per address
  (a new open closes the old). Rate limits `live` 600/min, `liveopen`
  20/hour per address. Tests: `site/ForestSite.Tests/LiveTests.cs`.

## The installer (2026-12-01, T-0529)

`wwwroot/install.ps1`, served as text/plain (`Program.cs` maps `.ps1`):
`irm https://forest.deter.cloud/install.ps1 | iex`. Finds the game (Steam
registry + `libraryfolders.vdf`, or `$env:FOREST_DIR`, or asks), refuses while
that copy of the game runs, keeps a BepInEx 5.4.x, else installs (over an older 5.x too) the pinned
5.4.23.5 x64 zip after a SHA-256 check, then the stable `ForestOverlay.dll` (GitHub's latest, which only `scripts/promote.py` moves, T-0475)
(`releases/latest/download/`, never the GitHub API) into `BepInEx\plugins`,
and the practice tools beside it, `ForestOverlay.Practice.dll` (T-0474; same
URL form; asked "Also install the practice tools? (y/N)", default no - an
install that already has the file updates it without asking; a failed
download warns and the install goes on; author 2026-12-08);
other `ForestOverlay*.dll` there (not the practice file) become `.old`, and both
`.pending` files go, so an older download in the game does not undo it.
It also puts `ForestOverlay.Updater.dll` into `BepInEx\patchers` (T-1280),
read as bytes out of the downloaded `ForestOverlay.dll` (`Export-Updater`; no
release asset, nothing loaded): the file the plugin would write on its first
launch, there in time to repair ModAPI's game code, so no restart is needed.
If that fails it warns and the plugin writes it as before. Tests, the whole
script on a throwaway game folder: `scripts/tests/test_installer.py`. A BepInEx bump changes the
version, the URL and the hash together. Decisions: decisions.md *One-command install*.

## Problem reports (2026-12-11, T-0549)

`POST /api/problems` (`ProblemReports.cs`) relays a runner's problem report
zip to a Discord webhook; decisions.md *Automatic problem reports*. Body =
the zip (`Content-Type: application/zip`, <= 8 MB, must start `PK`);
headers: `X-Install-Id` (required, <= 64, `[A-Za-z0-9-]`),
`X-Problem-Fingerprint` (required, hex <= 64), `X-Problem-Count` (int >= 1,
default 1), `X-Problem-Summary` (percent-encoded UTF-8, clipped to 200,
default "(no summary)"), `X-Plugin-Version` (cleaned, <= 40),
`X-Runner-Token` (optional; a known token names the runner, anything else
is "anonymous"). Answers: 200 `{sent:true}`, 400 bad input, 413 over 8 MB,
429 (`Retry-After`) past 5 an hour per install or 30 an hour in all, 503
no webhook set or Discord refused / unreachable (a 503 uses no cap slot and
no count, so the plugin's retry is not punished). No token is needed (a
crash can come before a registration); the per-address limiter `problems`
(60 an hour) sits in front.

**Bundles (T-0619):** an optional `X-Problems` header carries several
problems in one request: one per line (`\n`), each
`<fingerprint>\t<count>\t<summary>`, the whole value percent-encoded UTF-8,
at most 30 lines (more, an empty or malformed line, a bad fingerprint or
count = 400; one trailing newline is fine). With it the three
single-problem headers are ignored and the post is one message: a heading
("N problems"), a line per problem (summary, count, short fingerprint), then
the runner / install / report number / plugin version, cut with "...and N
more" to stay within Discord's 2000 characters, and the one zip attached as
`problems-<first fingerprint>.zip`. The caps count requests, so a bundle is
one; the install's counts add the bundle's problem counts and one report.
Without `X-Problems` the single-problem form below works as before
(v0.24.453). The encoded value is at most 8 KB (the plugin cuts at 7000
bytes, proxies refuse bigger headers); more is a 400. Kestrel's header
limit stays at its default.

The single-problem post is one message: the summary, runner (or "anonymous"), install id
(first 8), fingerprint (first 12), count, how many reports this install has
sent, plugin version, the zip attached as `problem-<fingerprint>.zip`,
`allowed_mentions` none and embeds suppressed. Everything a runner typed is
cleaned first (`ProblemReports.Defuse`: control / invisible characters out,
one line, `@`, `<`, markdown escaped). Kept: per-install counts only
(`problem_installs`: reports, problems seen, first / last time); the zip is
never written to disk.

The webhook URL is set by the owner on /admin -> Problem reports
(`GET` / `PUT /api/admin/problems`, owner only; table `problem_settings`).
It is a secret: only a discord.com webhook address is accepted
(`PbSettings.IsWebhook`), and no answer returns it - the page gets "set"
and the last 4 characters; saving an empty URL turns relaying off.
Tests: `site/ForestSite.Tests/ProblemReportTests.cs` (fake Discord).

## Next

**Open items here are tasks since 2026-10-07** (`python scripts/tasks.py list --open --area site`); this section keeps the detail.

1. ~~Other runners' PBs as comparisons in game~~ done (v0.24.155:
   `board.txt` + `Data/SiteBoard`, `Modules/PracticeRunModule.Site.cs`).
2. ~~A spot submission button in Practice; an admin page~~ done
   (v0.24.158-159; the author submitted and rejected one live).
3. ~~The player's state at a point of a run~~ done (2026-09-27, site
   only), cut with the redesign (author, 2026-12-19: the tool's own replay
   shows it; T-1289) - the API still serves it. It was: the spot page's
   *State* panel shows the selected run at the
   scrub time; a click on a line jumps there (that run, that moment).
   `/api/runs/{id}` serves `state: {channels, samples: [[t, v...]]}` -
   a preset (`Runs.ShownChannels`: health, stamina, energy, fullness,
   thirst, armour, cold armour, battery, body temp, stealth, cold, light;
   plus speed from the path) - and `?all=1` every channel, behind the
   panel's *Show all* (author: "a smaller preset useful for the runners").
   Values step (the last 5 Hz sample), not blended. **Carried items**
   (v0.24.161, author: "dynamically count items" + event-based):
   the `.run`'s item track, `i|<t>|<name>:<count>|...` - only changes
   (the first sample lists the bag, a used-up item is written 0), names
   are the game's database names (`Soda`, `EnergyMix`, `CamCorderTape`;
   the page spaces them out, `ITEMS` in app.js renames a few).
   `Game/ItemCounter` reads `PlayerInventory._possessedItems` (only what
   the player owns) with `AmountOf(id, false)` (held item included),
   **only after** a postfix on a writer of `InventoryItem._amount` ran
   (plus a full read every 5 s). `/api/runs/{id}` serves it as `items:
   [[t, name, count]]`; the panel's *Carrying* lists the items the run
   ever held, 0 dimmed. v0.24.160 recorded a fixed list as `item:<name>`
   channels instead - still read (only runs from that version).
4. **The map: terrain heightmap underlay, then 3D** - the 2D underlay
   is **done** (2026-09-27): v0.24.162's bridge call `call
   static:ForestOverlay.Game.TerrainDump Write` writes
   `config/ForestOverlay/terrain/` (heights uint16, splat alpha, texture
   colours), `python scripts/terrain-bake.py` (numpy + pillow) bakes
   `wwwroot/terrain/` (map.jpg 2048 px relief, heights.u16 1025^2,
   terrain.json; sea level 41.5 = Ceto `Ocean.level`); map.js draws it
   under the grid, fades it with "UNDERGROUND" while every ghost is 3 m+
   below the ground (caves, endgame). Heights checked
   against `Terrain.SampleHeight` at 4 points. **Aerial photo layer**
   (2026-09-27, site only): map.js draws the tiles of `/aerial/` (bake:
   `scripts/aerial-bake.py`, upload: `FOREST_SITE_ADMIN_TOKEN=... python
   scripts/aerial-upload.py`) over the relief, Photo / Ground / Relief
   on the map (remembered per browser; hidden with no `aerial.json`, which
   answers 204 then); tested with fake tiles only - no real bake uploaded
   yet. **3D view** (2026-09-27, site only): the map's 2D / 3D switch
   (2D stays the default) loads `wwwroot/map3d.js` (three.js 0.170, since
   2026-10-01 served from `wwwroot/vendor` - the CSP allows no CDN script;
   versioned via index.html's `data-map3d-src`): the heights as
   a coarse island mesh + a full-resolution patch around the runs, the
   relief or aerial tiles (level <= 5) on it, run lines bright up to the
   scrub time, ghosts, zones (spheres, turned boxes); orbit, or *Follow*
   centred on the focused run's ghost (only the viewer turns or zooms it); the terrain fades when the ghost is
   underground. Checked in headless Chromium (desktop, phone touch, fake
   aerial tiles); not yet on a real GPU / phone. Left:
   caves / endgame sections / overlook (not in the terrain - a mesh dump),
   which plane a save has. **Photo map** (v0.24.164-169, `Game/AerialCapture`
   -> `scripts/aerial-bake.py` -> `scripts/aerial-upload.py` -> the map's
   Photo / Ground layers): see *The photo map* below.
   (The plane line is done too, v0.24.163.) Originally: Known (bridge, 2026-09-27, Slot 2): one
   terrain, `Terrain.activeTerrain` = `MainTerrain`,
   `terrainData.size` (3500, 250, 3500), at (-1750, 0, -1742.63) - so it
   covers x -1750..1750, z -1742.63..1757.37; `heightmapResolution` 2049
   (4.2 M heights, ~1.7 m per sample), `alphamapResolution` 512 (the
   ground textures' mix - a colour map source). Plan: dump the heights
   once from the game (`GetHeights(0, 0, 2049, 2049)` - a big read: do it
   in rows from a bridge `call` or a small one-off plugin/debug action,
   not from `OnGUI`), bake them offline into a shaded-relief PNG (plus
   maybe tiles / a lower-res 1025^2 for phones) shipped in
   `site/ForestSite/wwwroot`, and draw it under the grid in `map.js` at
   world coordinates (x east, z north; the image's row 0 is z min). Caves
   stay a later mesh dump. 3D after (the same heights as a mesh).

## Security (review 2026-10-01)

Checked: every endpoint in `Program.cs`, `Store` / `Runs` SQL, the pages'
DOM building, the map uploads, the deploy (`site/deploy`, `site.yml`).
**Fine as it was:** every SQL query is parameterised (the one string-built
`PRAGMA table_info(<const>)` takes constants); the pages build the DOM
with `textContent` / `setAttribute` only (no `innerHTML`), links are
site paths; tokens are 192-bit random, stored as SHA-256, compared in
constant time (owner); the admin token travels in a header, not a cookie
(no CSRF); hidden runs are left out of every public read; the run /
submission downloads are `attachment` text; map uploads are owner-only
and every zip entry must match `UploadPath`; the deploy key can only run
`deploy.sh`, which only restarts the container.

**Fixed (site, no plugin change; `ApiTests` *security review*):**
- Anyone could **rename anyone's spot**: a new route (a moved zone) under
  another runner's segment id was the uploader's own row, and the spot
  page shows the newest route's name / category / description / "by".
  Now a copy takes the spot's labels and owner
  (`Store.SpotHolder`, `SeeRoute(copy)`; gotcha 72).
- An upload whose attempts were all refused still recorded its route
  (and its up-to-4 MB block): attempts are checked first now.
- The upload rate limit was keyed on the `Authorization` header - a
  made-up header per request was a new limiter each (memory, an hour):
  keyed on the address now.
- Spot submissions: at most 20 waiting per runner (each keeps its file).
- three.js came from jsdelivr with no integrity check, on the origin
  that keeps the admin token in localStorage: now `wwwroot/vendor`
  (npm's file, checked against its sha512; same bytes as the CDN's).
- Headers on every answer: CSP (`script-src 'self'`, no `unsafe-*`;
  `el()` sets `style` through the CSSOM), `nosniff`, `X-Frame-Options
  DENY` + `frame-ancestors 'none'`, Referrer-Policy, COOP,
  Permissions-Policy, HSTS (no `includeSubDomains`: other deter.cloud
  hosts are the author's). Checked headless: home, about, a spot in 2D /
  3D (232 world files), every admin tab - no violation, fonts load.
- `UploadPath`: `\z` instead of `$` (which also matches before a final
  newline), `[0-9]` instead of `\d` (every Unicode digit).
- The origin lock (`FOREST_ORIGIN_SECRET`), the container's lockdown
  (`compose.yaml`) and a network shared with Caddy only (`forest-site`,
  not Navidrome's): **on since 2026-10-01** - the author ran
  `site/deploy/README.md` *Hardening* 1-3; straight to the VPS answers
  403, through Cloudflare 200.

**Decided (author, 2026-10-01, on Claude's recommendation): both left as
they are**; asked again 2026-10-02 (author: runners link their socials
anyway; "deal with it however you think is best") - still left: the name
already defaults to the Steam name, and a fix splits every identity; the About page said the runner id is not anonymous (since T-0478 it says the id is random). Revisit the
first if a runner asks (fix: the plugin sends the Steam id once at
registration, the server derives the public id with a secret HMAC and maps
old ids over - it knows the old hash), the second if a takeover ever
happens.
- **Runner ids can be reversed to a Steam account.** The id is SHA-256 of
  a fixed prefix + the Steam id, and individual Steam ids are ~2^31
  values - a few minutes of hashing maps every id on the site back to its
  profile. The runner name defaults to the Steam name anyway, so little
  is hidden today; a real fix (a per-install secret, or a slow hash) would
  split every runner's identity in two. Decide before the site has many
  runners. **Fixed (T-0478):** every install's id is random; a runner
  registered under the hash is moved once by `POST /api/runner/rekey`.
  Attempt logs sent before the move keep the old id inside their hash
  chain (the runner can delete them, `DELETE /api/attempts/{id}`).
- After an admin's *Reset token*, the next registration of that id wins -
  anyone who knows the id (it is public in `board.txt`) could take it
  first. Rare; the admin can reset again. A one-time claim code shown to
  the admin would close it.
- No disk quota per runner beyond the rate limits (600 uploads / hour /
  address, 4 MB each, gzip-stored): watch `/var/lib/forest-site`'s size.

2026-10-04: one new runner write, `DELETE /api/spots/<id>` - token-checked
like uploads, owner-only, never another runner's runs, logged; the
Discord webhook's URL is a secret in `.env` and its posts carry no
mentions (*Spot categories, owners deleting spots, Discord PB posts*).

2026-10-10 (T-0232): `GET / PUT /api/admin/pbposts`, owner only (a named
admin's token gets 403 - the answer holds the runners'-spots webhook URL,
a secret). The URL must be a discord.com webhook address (no SSRF through
the admin page), is never logged (the Activity log keeps the request path,
not the body; the senders log their name), and reaches no public answer.
Runners' spots are a spam path the caps bound: their own 30 an hour and 5
a runner an hour, `allowed_mentions: none`, escaped and clipped names.
T-0294 adds two more such URLs to the same owner-only answer (community
and run spot webhooks), under the same Discord-only check and logging.

2026-10-04: the CSP's one frame, `frame-src https://www.youtube-nocookie.com`
(/compare's players, driven by postMessage; no YouTube script, no new
endpoint - *Compare: two YouTube runs side by side*).

### Audit 2026-10-04 (everything since 2026-10-01)

Checked: every endpoint again (run mode attempts / checkpoints / logs,
categories + their /admin editor and speedrun.com sync, spot submissions,
`DELETE /api/spots/<id>`, the Discord PB webhook, the attempt page's audit
log timeline), `Store` / `Runs` / `Attempts` / `Categories` SQL, every
`wwwroot/*.js` DOM sink, CSP / headers, rate limits, logs, the deploy,
`dotnet list package --vulnerable` (none). Probed locally only: path
traversal under `/world` / `/aerial` (404), a 5 MB chunked body (401
before the body is read without a token, 413 with one), admin with an
empty token (403). **Fine as it is:** all SQL parameterised (the
`Routes` / `Rows` string joins add constants only); no `innerHTML` anywhere
(the attempt page, timeline and admin categories build with `el()` /
`textContent`); attempt ids are checked (`IsAttemptId`) before any file
path; logs are never replaced and are someone else's only by a 409; the
webhook URL is config only (no SSRF), posts carry `allowed_mentions: none`
and escaped markdown, at most 30 an hour and only for community / run
spots; the speedrun.com sync calls a fixed URL; no token or webhook URL is
logged (startup says only on / off); reports name file names, not paths.

**Fixed (site, `ApiTests` *security audit (2026-10-04)*):**
- **Medium - a runner could wipe another spot's run files.** An owner's
  delete removed the whole `runs/<SafeName(id)>` folder, and `.s-x` and
  `s-x` share one (the dot is trimmed): upload a run on a look-alike id,
  delete it, and the other spot's `.run` files were gone (its rows stayed,
  its pages and downloads emptied). Files now go by run id; the folder
  only when empty.
- **Low - `$` in a spot or runner name broke the page.** `Pages.WithMeta`
  used `Regex.Replace` replacement strings: a name holding `$_` / `` $` ``
  pasted the page's own HTML into the description attribute (index.html
  twice, app.js run twice) on its spot / attempt page. Site markup only, no
  script of the attacker's (CSP); evaluators now.
- **Low - a long spot name stopped its PB post.** An upload's spot name
  reached `PbNews.Message` unclipped (Discord refuses > 2,000 characters):
  runner 40, spot 80 now.
- **Low - CI token.** `site.yml` had the default token permissions:
  `permissions: contents: read`.
- **Low - disk.** Run mode logs were capped per address only (3,000 an
  hour, up to 4 MB each). Now also per runner over 24 hours
  (`Attempts.MaxAttemptsPerDay` 5,000 starts / logs,
  `MaxLogBytesPerDay` 2 GB of log text; new `attempts.log_bytes`): past
  it a 413, which the plugin already treats as refused (the file goes to
  `uploads/attempts/refused` with the reason, never retried); a start
  refused runs offline. A reset every 10 s for 8 hours is ~2,900 attempts
  of a few KB. Left: a new runner id per registration (10 an hour per
  address) gets its own budget - the address limits still bound that.
- **Low - CPU per view.** The attempt view / page replayed and judged the
  whole log on every read. The judged result is cached per attempt
  (`Attempts.JudgedLog`, up to 64 MB of log text): logs are never
  replaced, so it is rebuilt only when the allow-list changes, a
  category is saved while its start's was not found, or the attempt is deleted.
- **Low - Discord spam.** Any registered runner could post up to the
  global 30 PB lines an hour: now at most 5 a runner an hour
  (`PbWebhook.PerRunnerPerHour`) on top.
- **Info - segment ids.** No length cap: now 1-80 characters on upload
  (`Runs.MaxSegmentId`; the plugin's ids are `s-` + 12-32 hex or legacy
  `spot.<category>.<name>` slugs of ~30, 80 matches the spot page's own
  limit and keeps a run folder's name under 255 bytes). Stored ids stay
  readable and deletable. 400 = the plugin sets the upload aside.
- **Info - link previews.** `og:url` came from the request's `Host`: now
  the configured `FOREST_SITE_URL` (default https://forest.deter.cloud).

**Open (not fixed - for the author):**
- **Medium - the container's runtime is never updated.** `compose.yaml`
  runs `mcr.microsoft.com/dotnet/aspnet:10.0`, and deploys only `docker
  restart`: ASP.NET / Kestrel security patches arrive only on a pull. On
  the VPS, monthly (Patch Tuesday): `cd /opt/forest-site && sudo docker
  compose pull && sudo docker compose up -d`. (`dotnet list package
  --vulnerable`: nothing in the app's own packages.)
- **Info:** GitHub actions are pinned by tag, not SHA. Still worth a look
  at `/var/lib/forest-site` now and then (disk). The two 2026-10-01
  decisions above (runner ids, token reset) stand.

Re-check after admin features: new endpoints go under the `admin` group
(its filter checks the token), owner-only ones check `IsOwner`, and any
new page text goes through `el()`.

### Audit 2026-10-11 (T-0084, the pre-1.0 audit)

The whole site again, with what came since 2026-10-04 (official runs, PB
embeds, `/api/admin/pbposts`, the attempt page's replay): the report with
every finding, its exploit sketch and fix is
[`docs/security-audit-2026-10.md`](security-audit-2026-10.md). Fixed (site
only): `/api/official` no longer replays every finished log when the
judged-log cache is full; the code look-up reads the judged log; one log
upload of an attempt at a time; draft categories are not readable through
`/api/categories/<id>/<v>`; a refused map upload clears nothing; admin
answers `no-store`, no `Server` header; runner ids lower case only. Open,
for the author (tasks/notes/T-0084.md): a copy of another runner's spot
becomes the spot's current route; attempt views replay on a cache miss;
draft rules through an attempt; format characters in names; no cap on
attempts per upload.

## Useful from the game later

- Terrain heightmap for 3D: readable live over the bridge
  (`Terrain.activeTerrain.terrainData` heights / size) - dump once to a
  file for the site.
- Caves need a mesh dump (not done; their colliders are in the cave
  scenes).
