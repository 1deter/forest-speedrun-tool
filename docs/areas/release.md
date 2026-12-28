# Area: releases and updates

How a change reaches runners: the version, the changelog, the tag, CI, the
in-game updater and the patcher. Read it before a release or any change to
`Core/UpdateChecker`, `Core/UpdaterInstaller`, `Data/UpdateStaging` or
`patcher/`.

## Releasing

After each plugin change that builds and passes tests; docs-only changes
need no version or tag. The steps: skill `release`
(`.claude/skills/release/`). `python scripts/bump.py 0.24.N "New: bullet"
"Fixed: bullet"` sets the csproj `Version`/`AssemblyVersion`/`FileVersion`,
`Plugin.PluginVersion` and the `CHANGELOG.md` section (`-f notes.md` for
longer notes); it does not commit, tag or push.

- **Changelog** (author, 2026-09-23, "all future updates"): `CHANGELOG.md`,
  one runner-facing section per release. CI puts the tag's section in the
  GitHub release and fails without one; the Updates tab shows the latest
  release's notes ("What's new in vX", "(installed)").

The author runs the latest release via the in-game updater (Slot 1).

- **Stable channel** (author, 2026-12-08, T-0475): every tag is published as
  a **pre-release**; GitHub's "latest" is the stable channel, and only the
  author moves it: `python scripts/promote.py 0.24.N [--since 0.24.M]` (checks the release's
  `SHA256SUMS.txt` against both DLLs from their download addresses, then
  `gh release edit --prerelease=false --latest`; `--check` only checks).
  Runners' updaters and the site's installer (`releases/latest/download`)
  take only the promoted release; testers opt into the newest with
  Settings > General > Test versions (`[Network] TestVersions`). A release
  made before T-0475 has no hash list and cannot be promoted.
- **Milestones** (author, 2026-12-09 / 12, T-0610): every finished task,
  loop rounds included, still cuts a pre-release for testers; runners get a
  stable release at a milestone (the first: the refactor done), or a patch
  only for a fix they need sooner. Each pre-release bullet starts with its
  group (`New:` / `Changed:` / `Fixed:`; `bump.py` refuses an untagged
  one), and the promote folds every pre-release section since the last
  stable one into ONE grouped section (`### New` / `### Changed` /
  `### Fixed`): `promote.py 0.25.N --notes` prints it with no network or
  writes, the real promote writes it into `CHANGELOG.md` (the pre-release
  sections stay below) and as the GitHub release's notes - commit the
  CHANGELOG change. The last stable release is the newest section already
  grouped; name it with `--since 0.24.N` the first time. Old untagged
  bullets count as Changed. When the version line moves to 0.25.N is the
  author's call; `bump.py` takes any version.
- **Confirming on a Dev build**: a task is confirmed on a Dev build of a
  commit that holds its commits as well as on a tag - the evidence says
  `Dev build of <sha>` (`tasks.py` checks the sha holds them, T-0610).

## Deploying by hand

Deploy fails with "user-mapped section open" if the game is running - close
it first. **A hand deploy into the author's install is fine** (author,
2026-10-10; it was refused from 2026-09-22 so the updater path stayed
tested): a branch build goes in with `scripts/deploy.ps1`, and the next
release the updater installs replaces it. `deploy.ps1` deploys the Dev
build (`-Release` the runners' one, T-0472), both files (T-0474;
`-NoPractice` deploys the run file alone and removes an installed
practice file - the Race / run-file check); a release is a Release build
with no test bridge, so after the updater installs one, deploy the Dev
build again before a bridge test, e2e or the post-release smoke
(docs/areas/plugin.md *Build*).

## First install

`irm https://forest.deter.cloud/install.ps1 | iex` (T-0529; the script lives
in the site, docs/website.md *The installer*): BepInEx 5.4 + the latest run
file and practice file in one step (the practice file is optional: a failed
download only warns, T-0474), plus the update patcher, taken out of the run
file (T-1280). The README leads with it.

## How updates work

**Two files since T-0474**: the run file `ForestOverlay.dll` is the whole
run install - it carries the shipped data files and the update patcher as
embedded resources and writes both out on startup; the practice tools are
the optional `ForestOverlay.Practice.dll` beside it (a plain library the run
file loads, never in the Race profile; docs/areas/plugin.md *Build*). A
release publishes both; a practice file of another version is never loaded.

```
tag vX.Y.Z -> CI builds + tests -> GitHub Release with ForestOverlay.dll
              + ForestOverlay.Practice.dll
  -> in game: startup check, Updates tab -> Download
  -> ForestOverlay.dll.pending beside the plugin (+ ForestOverlay.Practice.dll.pending
     when a practice file is installed)
  -> next launch: ForestOverlay.Updater (BepInEx/patchers) runs before plugins,
     moves each .pending into place, keeps the old file as .bak
```

- **Channels and hashes** (T-0475): the check asks `/releases/latest` (the
  stable release) or, with Test versions on, `/releases?per_page=1` (the
  newest, pre-releases included) - one API call either way. CI adds
  `SHA256SUMS.txt` (`sha256sum` of both DLLs) as an asset and the same lines
  under a "SHA-256" heading closing the notes (the Updates tab stops at it:
  `ReleaseJson.PlainNotes`). Every DLL the updater downloads - the update,
  its practice file, the practice file catching up - is checked against
  that list (`Data/ReleaseHashes`, tested) from the release's download
  address, never the API, and refused when it differs or the list names
  no hash for it; a list still 404ing right after publishing is a retry,
  like the DLL's own 404. `update_game` (bridge MCP) sets the checker's
  channel itself: `channel` newest (default, the tag just made) or stable.
- **Removing the practice file** (T-0475; the control is T-0562's):
  `UpdateChecker.StagePracticeRemoval` writes
  `ForestOverlay.Practice.dll.remove` beside it (the loaded file cannot be
  deleted in game); at the next launch the patcher moves the file to `.bak`,
  drops a staged `.pending` of it and deletes the marker
  (`PendingSwap.ApplyRemoval`, tested). `CancelPracticeRemoval` undoes it.

- **The practice file catches up by itself** (author, 2026-12-08, T-0474):
  at startup (Practice profile, `[Network] CheckAtStartup` on) the run file
  downloads the practice file of its own version straight into place
  (`UpdateChecker.FetchPracticeFile`, the release asset URL - no API call)
  when the installed one is of another version (its staged download
  failed), or once on an install's first two-file launch with none there
  (`[Updates] PracticeFileChecked`; an install that ran before, so an update
  from a one-file version gets the practice tools; the flag is set only
  once that download succeeded, or when nothing is missing - a launch that
  skipped it (network checks off, the Race profile) or failed tries again
  next time). A runner who deletes the file afterwards, or a new install of
  the run file alone, keeps it that way. The rules are
  `Data/PracticePackRules.ShouldFetch` and `CatchUpSettled` (tested); the
  notice says to restart.

- **A Dev build can send the update check elsewhere** (T-0864, for the
  T-0612 rig): `[Network] DevUpdateBaseUrl` (Dev build only; the key and
  the code are inside `#if DEV`, a Release build asks GitHub as before)
  moves every update request to `<base>/releases/latest`,
  `<base>/releases?per_page=1` and `<base>/releases/download/v<v>/<file>`
  (`Data/UpdateUrls`, tested). `tools/GcHammer/fake-release.py` answers
  those paths locally, so a rig runs the startup check on every launch
  with no API call (rule 4). Log: `Update check: Dev override - ...`.

- **CI's two jobs** (`build.yml`, T-0480): `build` runs read-only (build,
  tests, lints, `lint.py --tag` on a tag, both DLLs as an artifact);
  `release` (tags only, `contents: write`) takes that artifact, the
  CHANGELOG section, and publishes. Actions are pinned by commit SHA (the
  version in a comment; new SHAs from `git ls-remote`, never the API).

- **Version lives in two places** — `ForestOverlay.csproj` and
  `Plugin.PluginVersion`. They must match; the updater compares against the
  latter.
- **Every release has a `CHANGELOG.md` section** (author, 2026-09-23: "for
  all future updates"). `## vX.Y.Z - date`, a few short runner-facing
  bullets. CI copies the tag's section into the GitHub release body
  (`body_path`) and **fails the release if the section is missing**; the
  plugin's Updates tab reads the body from the release JSON it already
  fetches (`ReleaseJson.ExtractNotes`) and shows it - "What's new in vX"
  for an update, "(installed)" once it is the running version. Write it in
  plain words; hard-wrapped lines are joined in game.
- **A tag publishes before its DLL is attached.** Wait for the assets (both
  files; `session-start.py` checks both), not the release, before telling
  anyone to update. The plugin reads a release with no
  DLL as "still being published" and re-checks every minute.
- **An attached DLL can still 404 for a while.** On v0.19.1 the API listed the
  asset as `uploaded` while the runner's download got GitHub's 9-byte
  `Not Found` (Unity 5.6's `UnityWebRequest` does not flag a 404), even though
  a curl from here already got 200. Since v0.19.2 the updater treats a 404 or
  a tiny non-DLL body as "not downloadable yet" and retries every 30 s. Anyone
  on 0.19.1 or older who hits it just clicks Download again later.
- **Never poll `api.github.com` to watch a release.** Anonymous API calls are
  limited to 60 an hour *per IP*, shared with the author's own game — polling
  once locked their in-game update check out for an hour. Poll the asset
  instead; downloads are not API calls:
  `curl -s -o /dev/null -w '%{http_code}' -L https://github.com/1deter/forest-speedrun-tool/releases/download/vX.Y.Z/ForestOverlay.dll`
  (200 = attached).
- **A runner's data all lives in `BepInEx/config/`** (`ForestOverlay/segments/my-segments.txt`,
  older `locations/my-spots.txt`, `savestates/`, `runs/`, plus
  `com.deter.forestoverlay.cfg`): moving or replacing the BepInEx folder
  takes it along (maks, 2026-09-25, lost his spots that way) - copy
  `config/ForestOverlay` back with the game closed.
- **Rollback:** close the game, delete `ForestOverlay.dll`, rename
  `ForestOverlay.dll.bak` to `ForestOverlay.dll` (and the same for
  `ForestOverlay.Practice.dll`: the two must be of one version). A download that is not the
  ForestOverlay assembly is renamed `.rejected` and never installed; if
  that leaves no `ForestOverlay.dll`, the patcher puts the `.bak` back.
- **Any plugin file name (v0.23.7).** The download is always staged as
  `ForestOverlay.dll.pending` beside the running plugin
  (`Data/UpdateStaging`); a plugin running as e.g. `ForestOverlay(1).dll`
  renames itself to `ForestOverlay.dll.bak` at download time (a loaded
  DLL can be renamed on Windows), so the restart leaves one
  `ForestOverlay.dll`. At startup `UpdateChecker.TidyPluginFolder`
  deletes a stale `<other name>.dll.pending` and renames any second
  ForestOverlay assembly in the folder to `.old` (the practice file and its
  `.pending` are not strays, `UpdateStaging.MaybeStrayCopy`). Installs older than
  v0.23.7 under another name need one manual rename - their code stages
  the wrong name.
- **The patcher updates less reliably than the plugin** — it is loaded while
  the game runs, so `Core/UpdaterInstaller` swaps it by renaming the loaded
  copy aside. Keep `patcher/` small and its behaviour stable.
- **The patcher DLL holds two patchers.** `Updater` swaps in a staged
  plugin; `ModApiFix` (T-0246) targets `Assembly-CSharp` only when it
  references ModAPI's `BaseModLib` (one Cecil read of its references per
  launch, ~1 ms warm / ~30 ms cold) and repairs ModAPI's dropped
  parameter defaults (`DefaultRepair`, gotcha 106). It tells the plugin
  through the AppDomain key `ForestOverlay.ModApiFix` (count repaired, or
  -1 failed); the plugin (`Game/ModApi`) stays off with a notice when
  ModAPI is loaded and the key is missing (the patcher was installed or
  updated this launch: "restart once") or -1 (failed: "send us your
  log").
- **Manual test without a release:** save any ForestOverlay.dll as
  `BepInEx/plugins/ForestOverlay.dll.pending` and launch.
- **Confirmed end to end in game (v0.16.2 -> v0.16.3):** check, Download,
  restart, installed, `.bak` kept — and the plugin replaced the loaded patcher
  by renaming it aside.

## Known issues for runners

- **A renamed plugin** (`ForestOverlay(1).dll`) on a version older than
  v0.23.7 never updates - the runner renames it to `ForestOverlay.dll`
  once, game closed.
- **Installs older than v0.16.2 cannot download updates**; older than
  v0.19.2 can hit the post-release 404 (click Download again later).
- **With ModAPI** (e.g. UltimateCheatmenu), an install by hand (the DLL
  alone) shows "MODAPI FOUND, restart the game once" on the first launch and
  keeps the overlay off; from the next launch both run. The site's installer
  places the patcher itself, so it needs no restart (T-1280).
- **"Game already running" from Steam after a restart to install**: Steam
  still counts the closed game. Up to v0.24.499 the game came back about
  two minutes later and could show empty save slots; close Steam, open it
  again and start the game from it. Fixed by T-1750 (docs/game-notes.md
  *Restarting the game from inside it*). Where the game could not reach
  Steam at all, a window says what to do and no game is started (T-2645).
- `gh` is not installed on this machine: release pages cannot be edited
  from here. CI writes every release's notes from `CHANGELOG.md`.

## Gotchas

One line each, numbered as in [`docs/gotchas.md`](../gotchas.md) (full story, version and fix - read the entry before working near it). A new lesson gets the next number there and its one line here, in the area it belongs to, ending with its marker: `[check: <lint / test>]`, `[check: T-n]` (the task building it) or `[judgement]` (`lint.py` checks it; T-0009).

10. **What only `deploy.ps1` copies is missing for runners** - ship data inside the DLL. [check: lint.py check_deploy]
15. **Unity 5.6's `UnityWebRequest` ignores 404** - check `responseCode` yourself. [check: lint.py check_web_requests]
44. **Measure before the changelog claims a number.** [check: stop.py changelog number]
65. **A release chain must stop when a step fails** - join a script edit to the bump with `&&` (v0.24.172 shipped empty). [check: lint.py versions + pre-push]
92. **The plugin's SDK project compiles every `.cs` under the repo** - a new top-level project folder goes into `ForestOverlay.csproj`'s `Remove` lines in the same commit; build the plugin before pushing. [check: lint.py removes]
106. **Another mod's rebuilt Assembly-CSharp can kill Mono under our reflection** (ModAPI's dropped parameter defaults) - the patcher repairs it; a silent launch crash with a mod present: bisect, flush the log. [check: test DefaultRepairTests]
