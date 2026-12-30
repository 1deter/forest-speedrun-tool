# Area: the website (`site/`, forest.deter.cloud)

ASP.NET Core (.NET 10) + SQLite + plain HTML / JS on the author's VPS,
linking the plugin's pure `src/Data` format files. The rules every site
change follows are in [`site/CLAUDE.md`](../../site/CLAUDE.md) (loaded by
itself when you open a file under `site/`); the site's decisions in
[`docs/decisions.md`](../decisions.md) *Site*; open work:
`python scripts/tasks.py list --open --area site`.

## What it is for

- **Shared runs and a web viewer** (runner request): everyone's runs of a
  spot against yours, in the style of Momentum Mod - lines, ghosts, splits.
- **Leaderboards are comparative, not competitive** (docs/decisions.md
  *Conventions*): lines and ghosts, no verified ranking, so no anti-cheat.
  Deleting a run and flagging a time faster than the golds is enough.
- Later: 3D terrain from the heightmap, caves (need a geometry dump), a
  scrub bar, annotations.

## Where we are

Spots, runs uploaded from the game (off until the runner says yes once,
T-0457; on an install that said yes a test run that finishes uploads - delete it, docs/bridge.md *Test spots*), other
runners' PBs as comparisons, the admin page, spot submissions, the photo
map (recaptured 2026-10-03 on v0.24.222) and the 3D world of the game's
own models (surface, caves, the endgame lab; per kind switches, texture
packs).

## The pages' files (the redesign, T-0961 / T-1283)

- `app.js` is the frame only: `el`, `api`, `send`, `runTime` ("0:41.208"),
  the header, and the router. One file per page registers itself:
  `pages.<name> = { tab, wide, old, deep, open(parts) }` - `tab` = the header
  word lit, `wide` = the 1560 px page (the top bar is that wide on every page), `deep` = how many path parts it takes
  (1), `parts` = the path, split.
  `notFound()` is the one page for missing and private.
  The server sends it as a 404 (`NoPage`); a missing or private run stays 200,
  so the status does not tell which private runs exist. A new page needs its
  own `MapPage` in `Program.cs`, or it answers 404.
  Back, Forward and reload return to the place the reader left (kept as `y`
  in the history entry, gone to once the rows are there); a page does nothing
  for it.
- A page that cannot load calls `failed(e, name)`: its name, the reason, TRY AGAIN.
- COMPARE's tab returns to the comparison of this visit (`cmpLast`), CLEAR
  starts anew; a spot with over 12 runners shows 10 and SHOW ALL, so the splits
  stay in view (T-1304's picks, the author's to overturn).
- `style.css` is the accepted mock's stylesheet with the mock's class names
  (tokens, bands, **one table standard**: decisions.md *The site's tables, one
  standard*). Draw a page with the mock's own markup; a new rule only when
  the mock has something the file does not.
- `old: true` puts a page in `#view.old`, where `old.css` (the look before the
  redesign) applies and `style.css` does not. A redesigned page drops the
  flag. When the last page has (admin: T-0607), `old.css` goes.
- `practice.js`: also the one search of RUNS and PRACTICE: a list page draws
  itself as `show(listSearch(<its own table>))` (docs/website.md *Spot
  categories*).
- `replay.js`: `ReplayBar`, the one replay bar of a spot's and a run's page
  (its use is in the file's head). It has the clock, keys, speed and view
  words; the page draws the map from `onTime` / `onView`.
- `replaymap.js`: `ReplayMap`, the map of those two pages with FULL SCREEN,
  the views and the bar in one (its use is in the file's head). It draws with
  `map.js` (2D) and `map3d.js` (3D and FOLLOW, loaded when first opened).
  One map for everyone: no options on it (author, 2026-12-19).
- `attempt.js`: a run's page. Every time on it is the **run's timer**, the
  map, the bar and the check's findings included.
- `spot.js`: a runner's dot puts the run on the map, the row picks whose
  splits show. VS is by default the record (for the record: the next run on
  the map); its list is best segments, the record, the reader's own best and
  the runs on the map. Gold = nobody did the segment faster.
- RUNS and a board (T-1300): `home.js` (`runRows()` = the list's rows as
  text, for the search too) and `category.js` (`rulesBand()` = a category's
  rules as the band a run's page also shows); docs/website.md *A category's board*.
- `GET /api/me/best`: the signed-in runner's best run per board and spot,
  with its place (the account page). The spots `newgame-<category id>` (the
  tool saves a new-game category's runs there, bridge runs too) are in no
  list a runner sees, only in `GET /api/admin/spots`; `?spot=<id>` gives
  one spot's place, those too, for its own page. `DELETE /api/src/link` works from the
  site's sign-in too (UNLINK).

## Commands

```bash
dotnet test site/ForestSite.Tests      # stop a running forest-site preview first (it locks ForestSite.exe)
python scripts/site-smoke.py           # every page in headless Chromium over a throwaway local copy (CI runs it before the deploy)
```

The browser smoke (T-0011) seeds a temp site from
`site/ForestSite.Tests/smoke-run.foseg` (`SmokeFixture_Uploads` keeps it
uploadable) and fails on a page that does not render, a console error or
CSP violation, a page exception or a failed same-origin request. A new
page goes into its `PAGES` list.

- Run it: the preview `forest-site` (`.claude/launch.json`,
  `http://localhost:5080`, owner token `local-admin`); an agent in its own
  worktree runs `dotnet run --project site/ForestSite --urls http://localhost:5083`.
- Env (`/opt/forest-site/.env`): `FOREST_ADMIN_TOKEN` (the owner),
  `FOREST_BOT_TOKEN` (the knowledge bot's token for its live settings, the
  same value in the bot's `.env`; unset = those endpoints answer 403),
  `FOREST_ORIGIN_SECRET`, `FOREST_DISCORD_WEBHOOK` (only the fallback for a
  PB webhook left empty on /admin -> PB posts, T-0294), `FOREST_SITE_URL`.
- Deploy: every push to `main` touching `site/` or the
  `src/Data` files the site uses (listed in `site.yml`'s `paths:` with the
  Data csproj, T-0477; a new file the site starts to use goes on that list)
  deploys (`.github/workflows/site.yml` -> `site/deploy/deploy.sh`;
  one-time setup [`site/deploy/README.md`](../../site/deploy/README.md)).
  Watch a deploy: skill `deploy-watch` (`scripts/watch-deploy.py`; a new
  query string each poll - Cloudflare caches a `?v=` URL).

## The formats (all text, all already written by the plugin)

- **`.foseg`** - one segment: `Data/SegmentBundle` (header, `[segment]`,
  optional `[startstate]`, `[attempt]` sections). Tested round trip.
- **`[segment]` block** - `Data/SegmentFormat`: id, name, category, spawn,
  start / check / end triggers (`Data/Segments.cs`, `TriggerParser`),
  `split = <name>` after a check / end line (v0.24.146), restore,
  startstate hash, `run = <category>`, `newgame = <difficulty> <plane
  spawn>` (a new-game run spot, T-0595), `copyof = <category>` (a practice
  copy of a full run: never offered On the site, T-0762), notes.
- **`.run` (an attempt)** - `Data/AttemptFormat` (pure, tested): `anchor`,
  `recorded`, `duration`, `route`, `splits|t1|t2...` (checkpoint times,
  cumulative, ms; the end is `duration`), `runner|<id>|<name>`,
  `channels|...`, `s|t|x|y|z|speed` (30 Hz path), `v|t|...` (5 Hz state).
  Files before v0.24.146 have no `splits` / `runner` lines.
- **Splits maths** - `Data/SplitTable` (PB, golds, sum of best, average,
  deltas, LiveSplit colours). The site should reproduce the same numbers;
  porting this file (or its tests) keeps both sides honest.
- Coordinates are Unity world metres (y up); the surface map spans about
  -1750..1750 on x / z; caves are below the terrain (y < 0 in places).

## Local work

**The local preview versions its assets at startup** (`app.js?v=<hash>`,
computed once): after editing `wwwroot`, restart the `forest-site`
preview or the page keeps the old script and CSS (a deploy restarts, so
live is fine). Test runs for the local site: post a `.foseg` with a
registered local runner (`/api/register`, then `/api/runs` with the
token); an attempt's `runner|` line must be that runner's, or it is
refused as "another runner's attempt".

**Testing the plugin against a local site** (preview `forest-site`,
`http://localhost:5080`, owner token `local-admin` from
`.claude/launch.json`): `set ..._modules[upload]._url.Value
http://localhost:5080`, and back to `https://forest.deter.cloud` after.
The author's config holds a **live token** now: leave it in place (the
local site answers 401 - enough to test a request path; a session may
not copy the token aside) or, to test a full registration locally, clear
it, and after setting the Url back clear it once more and restart: the
live runner comes back from `%APPDATA%\ForestOverlay\runner.txt`
(T-1059; check it has a line for the live site first, never print it -
without one, the author's **Reset token** on the live `/admin`). A local test
that sets `_tokenBad` (401) needs `set ..._modules[upload]._tokenBad false`.
(The plugin's Submit button and `SubmitSelected` are gone, T-0495.)

## The reference: [`docs/website.md`](../website.md)

Read the section for what you change:

| Section | Read it when |
|---|---|
| *What is built* | Endpoints, the admin page, clean paths, admins and tokens |
| *How spots get onto the site* | Owners, community spots, submissions |
| *The photo map* | The aerial capture / bake / upload pipeline |
| *The 3D world* | Anything in `map3d.js`, the model / texture exports |
| *Caves on the 2D map* | `cave-bake.py`, underground drawing |
| *Spot categories ...*, *Compare*, *Buildings ...*, *Item list* | Those features |
| *Next* | Detail behind the site's tasks |
| *Security* + *Audit 2026-10-04* | Any endpoint, auth, CSP or upload change |

## Gotchas

One line each, numbered as in [`docs/gotchas.md`](../gotchas.md) (full story, version and fix - read the entry before working near it). A new lesson gets the next number there and its one line here, in the area it belongs to, ending with its marker: `[check: <lint / test>]`, `[check: T-n]` (the task building it) or `[judgement]` (`lint.py` checks it; T-0009).

63. **An image read at the same path can be the old picture** - name every test shot uniquely before comparing. [judgement]
64. **A Unity PPtr's file id is relative to the file holding it** - resolve through the referencing file's externals (`ref_key`). [judgement]
66. **Uploaded files cached for a day need a version in their URL** - build stamp in the json, `?v=` on every file. [check: UploadedSetUrlTests]
67. **Scene files hold placeholders, not the world** - LOD-spawned trees / rocks / cave walls need the in-game dump; a look can come from more than `_MainTex`. [judgement]
68. **Texture size = UVs x the material's tiling** - export `m_Scale`; render the local site at the spot and compare with a game `shot` before calling a render fix done. [judgement]
69. **A subclass can override the spawn's scale** - `LOD_Cave.SetLOD` scales the piece like its placeholder; read every override (`ilscan refs set_localScale`) and check a spawned object live against its placeholder. [judgement]
70. **An object's origin is not where its mesh is** - cave grounds / mountains sit at 0,0,0 with world-space vertices; chunk by the mesh's bounds. For a hole, `call static:UnityEngine.Physics OverlapSphere x,y,z r` names what is there. [judgement]
71. **A `?v=` the server ignores protects nothing** - index-named files + a page holding the old json = a mixed world (Cave 6's "leaves"); the server refuses another build. Reproduce on a fresh load before blaming the data; ask how long the page was open. [check: ApiTests.WorldFilesOfAnotherBuildAreRefused]
72. **A check per row is not a check per thing** - a spot is many routes and shows the newest one's labels: a new row could rename it. Ask who can create the row that wins, not only who can edit one. [judgement]
73. **Diff a switch's two outputs before shipping it** - the "-dry" photo layer was the wet one (the ocean never draws in the capture) and "eye adaptation off" did not hold; compare on / off results and read a setting back before building on it. [judgement]
74. **A check against a clamped result must clamp its input too** - the 3D patch, clamped inside the map, never "covered" a centre near the edge and was rebuilt every 0.4 s (the white flicker). [judgement]
75. **Switch layers off before fixing what a symptom looks like** - the "lakes over land" were the sea plane in inland pits, not the lake models; hide models / sea / patch in turn, and a raycast that hits nothing is not a model. Corrected 2026-10-03: those pits ARE water in game (only the sinkhole is dry) - check a "dry" verdict in game. [judgement]
76. **A game can have more than one distance switch** - LOD_Manager's ranges and 963 `LOD_GroupToggle`s with their own; a shape cut at a tile edge = a switch on the tile's centre (`ilscan refs PlayerCamLocation::PlayerLoc`). [judgement]
77. **A scene object can be moved at run time** - the yacht stands 130 m from its scene position (a positive handle under a spawned root); check an exported object against `find` before chasing its look. [judgement]
78. **A folder read whole turns a diagnostic dump into data** - test `placed-*.txt` dumps went into the export (and the diff matched them against themselves); keep them out, check against a clean input; key "the game lists it" on paths, not places. [check: world_checks.py duplicates]
83. **A picture can depend on load order** - a diff that bisects to something unrelated: rerun the old build with delayed files (`site-measure.py DELAY`) before blaming the change. [judgement]
85. **Count what a batch would merge before building it** - BatchedMesh by material was slower: ANGLE's multi-draw is a loop (an item ~ a draw call) and 623 distinct textures meant almost nothing shared a material. [judgement]
86. **A shadow with no object: the object is behind the camera's clip** - the capture camera sat by the terrain inside the south mountains' models; place it by the tallest renderer. [judgement]
88. **An image library's resize can read the alpha as coverage** - Pillow's RGBA thumbnail premultiplies; Standard textures keep smoothness there (0) and 19 lab textures exported black. Resize colour and alpha apart; count black textures after an export. [check: world_checks.py near-black]
