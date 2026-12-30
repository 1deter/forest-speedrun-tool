# Rules for plugin code (`src/`)

Loaded by itself when work touches `src/`. The map of features to files,
the UI and the plugin's gotchas: [`docs/areas/plugin.md`](../docs/areas/plugin.md);
how features behave: [`docs/areas/plugin-concepts.md`](../docs/areas/plugin-concepts.md).

## The module contract

`Plugin.cs` does lifecycle and composition only. Every feature is an
`OverlayModule`; adding one is a class in `src/Modules/` plus one line in
`BuildModules()` naming its kind (`host.Register(ModuleKind.X, () => new XModule())`:
the Race profile never constructs a Practice or Dev one, T-0471). Each declares its `Kind` (Core, Practice or Dev; the
table in docs/decisions.md *Module kinds*), and the `kind` lint refuses a
`Find<T>()` from a Core module to a Practice or Dev one (T-0465): the
Practice / Dev module sets an interface or a Settings part on the context
instead (`Core/ModuleServices`, T-0470). A Dev module's file is in the
csproj's `DevSources` and its `host.Register` line in `Plugin.BuildModules`
sits inside `#if DEV`; shipped code names a dev type only inside `#if DEV`.
A Practice module ships in the practice file (T-0474): its file goes in
`practice/Sources.props` and its `host.Register` line in
`src/Practice/Pack.cs` at its `PackSlot` (`lint.py runfile`);
practice-side Dev modules go in `PracticeDevSources`, registered inside
`#if DEV` there.
Both `-c Release` and `-c Dev` must build (CI builds both;
docs/areas/plugin.md *Build*).

Modules never reach for globals or each other — shared services arrive via
`ModuleContext`; `Host.Find<T>()` covers the rare genuine collaboration.
Every module is individually try/caught at every hook: one that throws is
disabled and logged, the rest keep running. The bridge reaches a module by its Id
(`OverlayPlugin._host._modules[upload]`, T-0461), not its position; the
order in `BuildModules()` is the order of every hook, so a module that
needs another's state set first is registered after it.

## Rules for modules

- **Never allocate in `DrawTab`/`OnGUI`** or a per-frame `Tick` path. Build
  strings when their value changes (`Data/TextMemo`), read hot game fields
  through `Game/FastField`, and cache `GUIContent`. Long lists must be
  virtualised.
- **Declare `IsPracticeOnly`** if it writes game state, and call
  `Ctx.Practice.Mark(...)` at each entry point that does; run mode refuses
  practice features through `Ctx.Run.Refuse(...)` at the same entry points.
- **Pure logic goes in `src/Data`** with tests (`tests/CLAUDE.md`).
- **One log line per action** a runner takes, so a report zip tells the story.
  It starts with a literal prefix (`"Name: " + ...`); a message built
  elsewhere names its prefix in a `// log: Name` comment on the call. Then
  `python scripts/log-catalogue.py` and the prefix's `Meaning:` line in
  `docs/log-lines.md` (the lint fails until both are done).
- **A setting is declared once** (T-0954; decisions.md *Settings registry*): the
  module that owns the value declares its row in `Initialise`
  (`ctx.Settings.Tick(this, SettingGroups.X, order, id, label, entry)`, also
  `Choice`, `Slider`, `ActionWord`, and `Part` for a row the kit has no shape
  for). The registry draws it in its group, lights it for a notice, writes and
  logs it; `.Ask` / `AskOnce` puts it in a first-open box. No page lists
  another module's rows by hand, and a new group is one line in
  `SettingGroups` (`Data/SettingCatalog.cs`); a band's note or tick is
  `BandNote` / `BandTick`, a column beside the rows a page's `Aside`.
  `lint.py registry` refuses a kit row (`MenuRows.TickRow` / `Choice` /
  `SliderRow`) drawn by hand in a moved page's file (T-0958).
  Moved: GENERAL, DEATHS, GAME, PAINT, Views' RUN LINES and REPLAY, Edit
  HUD's element pages, THE COLUMN and a value's page, the Practice EDIT
  frame (T-0957; a per-item scope is a page whose rows read the picked
  item, `PageBands` sets a page's band gaps). Still their own draw code:
  Views' WORLD, Edit HUD's Values link rows and profile row.
- **A command of the command line is declared once** (T-1441): the module that
  has the feature adds it in `Initialise` (`ctx.Commands.Add(this, order, new
  CommandDef {...})`), its arguments read when asked, so they are the values of
  now; `Run` returns a `CommandOutcome` (Quiet when the screen shows it,
  Refused when the feature has said it). Reading and running a line:
  `Data/CommandLine`, `CommandRunner`, `CommandSession` (tested).
- **A new option, key or drawing names the feature it needs** (T-1250): a feature
  ticked off in OVERLAY FEATURES must leave nothing that looks available. The
  module's `Feature` gates its tab, page, keys, HUD, screen, commands and
  Edit HUD rows. What it does **not** gate is `Tick`: whatever Tick applies or
  draws in the world tests `Host.FeatureShown(...)`, and a running thing stops
  in `FeatureTurnedOff`. A key of another feature sets `map.Registering` (and
  `RegisteringAlso` when two offer it); anything but its key that runs a
  bind's action asks `HotkeyMap.Shown` first. Code only borrowed from another
  feature works with that one off (a replay flies without Views).
- **A change to what a replay shows updates its part of the showcase**
  (`tests/rounds/showcase.py`; docs/bridge.md *The rounds of the test plan*).
- **Lay panels out vertically**, not packed across a row at fixed offsets —
  that clips on narrow widths.
- **If it can fail invisibly, show why on screen.** A dead toggle, an empty
  search and a timer that never starts were all reported as "nothing happens".
- **Variable text goes through `Core/UiText.Draw`** — status lines, errors,
  descriptions, anything whose length is not fixed. It wraps to the width
  given, takes the height it needs and returns it; the caller adds that to
  `y`. A fixed `WinPx.Label(new Rect(x, y, w, 20), text)` is only for short
  constant text and virtualised list rows. Controls go through `Core/WinPx`,
  never raw `GUI.*` (crisp text in the scaled F2 window, T-0360; lint). The author reported clipped text
  three times in one session (cut in half when wrapping in 20 px, cut off
  on the right when not, running under the list) — this rule is the fix.
  A message goes **where the click was** (under its button); with no panel
  open it goes to `Ctx.Notice` (upper middle, a few seconds).
