# Legacy: the search mode

> **Legacy design** (author, 2026-12-24; decisions.md *One UI, the search menu
> on top*). Kept as a record, not planned and not in the tool. The code was
> taken out in v0.24.503 (T-2190); it last stood in commit `d164887a2`
> (`src/Modules/MainWindowModule.Modes.cs`, `src/Data/SearchIndex.cs`, `SearchRank.cs`, `SearchLabels.cs`). Mock: [`T-0482.html`](../mocks/T-0482.html).

This is the old search view that stood in for the window. **The search menu
itself is not legacy**: `/` opens the command line on top of the one UI
(decisions.md *The command line*).

The note as it stood (T-0713 groundwork):

Short design note (T-0767, 2026-12-16). The redesign itself waits for
after 1.0 (decisions.md *The fullscreen menu as built*: no MODE picker
until the search menu and the panels mode are redesigned on the polished
overlay). This note says what exists, the seams a redesign can build on,
and the questions for the author when the work starts. Nothing here is
decided.

## What is built (T-0482, fixes T-0576 / 0577 / 0582 / 0585)

- `[UI] Mode = Search` (no picker in 1.0; the cfg still takes it) shows the
  search menu instead of the window. `/` (`panel.search`) opens the typed
  command line since T-1441 (decisions.md *The command line*), the search
  menu's redesign: what is below is the hidden mode's old view.
- Rows: one per tab, Edit HUD, Help, every hotkey (but tab keys), every
  setting not hidden (`SearchLabels.IsHidden`), HUD values by Edit HUD's
  names. Enter acts: a tab opens, a key runs, a HUD value toggles, a setting
  opens its tab (Settings when it has none). `?` is the help page.
- Ranking: `Data/FuzzyFind` (gap-limited subsequence, word starts score
  best) through `Data/SearchRank` (stable, every match reachable).

## The seams (T-0767)

- `Data/SearchIndex`: the rows as one tested list (label, match text, kind,
  target, help line) instead of five parallel lists; kinds by name
  (`SearchLabels.Kind*`).
- `OverlayModule.AddSearchEntries(SearchIndex)`, called through
  `ModuleHost.AddSearchEntries` (try / caught per module, as every hook)
  each time the search opens, after the menu's own rows. A row with
  `KindAction` and a `System.Action` target runs the action (Edit HUD now
  goes this way too). No module adds rows yet: 1.0's search is unchanged.

## What a redesign would add (candidates, not decided)

- Content rows from the modules: spots (load one: T-0585 found the search
  knows no spot), categories (start a run), own runs / ghosts, the run
  results. Each module owns its rows through the hook; the practice file's
  modules add theirs only when it is loaded, so the run file's search never
  lists a practice tool (rule 12).
- The fullscreen menu's look (docs/ui-pass.md frames) instead of the old
  window style the search view still draws.
- Ranking by use (recent / frequent first) - would need a small usage file;
  also the usage data the author wanted for deciding which modes to keep
  (decisions.md: modes are sunset by how much runners use each).

## Questions for the author (when T-0713 starts)

1. Is search a mode of its own again, or only the `/` overlay on top of
   the one window?
2. Content rows (spots, categories, runs) or settings / commands only?
3. Usage counts for ranking and for the sunset decision: kept locally only,
   or sent with a report?
