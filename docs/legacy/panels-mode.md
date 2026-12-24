# Legacy: the panels mode

> **Legacy design** (author, 2026-12-24; decisions.md *One UI, the search menu
> on top*). Kept as a record, not planned and not in the tool. The code was
> taken out in v0.24.503 (T-2190); it last stood in commit `d164887a2`
> (`src/Modules/MainWindowModule.Modes.cs`, `src/Data/PanelLayout.cs`, `PanelPlace.cs`). Mock: [`T-0482.html`](../mocks/T-0482.html).

The note as it stood (T-0713 groundwork):

Short design note (T-0767, 2026-12-16). The panels mode (the mod-menu
style windows) waits for after 1.0 (decisions.md *The fullscreen menu as
built*). What exists, what a redesign has to settle, and the questions for
the author. Nothing here is decided.

## What is built (T-0482, fixes T-0579 / 0580 / 0585)

- `[UI] Mode = Panels`: a launcher (a short list of the tabs, EDIT HUD in
  its title row) and one movable window per opened tab, several at once,
  each drawing the module's own `DrawTab`
  (`MainWindowModule.Modes.cs` *Panels mode*).
- A new panel goes to the first free place (`Data/PanelPlace`: right of
  the launcher, then left, then above; least overlap when none is free). A
  closed panel is placed afresh next time. Since T-0772 the launcher's
  place and the open panels' places are kept in
  `config/ForestOverlay/panels.txt` (`Data/PanelLayout`, tested): written
  once a move, an open or a close is over, put back on the session's
  first draw; a place that no longer fits the screen is placed afresh.
  Known edges for the redesign (checker, T-0772): open panels are tracked
  by tab position, so a module that fails mid-session shifts them; a place
  saved partly off screen restarts afresh; a launcher reset to its default
  place is not kept clear of restored panels.
- Look and pause: the old window frame and plain rows; the black backing
  only when opened from the game's pause list. The fullscreen menu's rules
  (opaque backdrop, single player paused) are tied to Window mode
  (`_fullscreenNow`), so panels do not get them.

## What a redesign has to settle

- **Pause or not.** The fullscreen menu pauses single player; panels are
  the one way to keep a tool open over a running game. A panel that stays
  open while playing needs its own input rules (which keys reach the game)
  and must never draw in an official run (decisions.md: no drawing in
  official runs).
- **Tabs laid out for a small panel.** Every tab is now designed for the
  fullscreen menu's width (docs/ui-pass.md); a panel needs each tab to lay
  out at a narrow width (src/CLAUDE.md: lay panels out vertically) or a
  per-tab panel size.
- **Remembered layout.** Built as groundwork (T-0772, one file for the
  install); per category or profile is still the author's question below.
- **Look.** The polished frames' styles instead of the old window frame.

## Questions for the author (when T-0713 starts)

1. Panels over the running game (no pause), or only over the paused game
   like the fullscreen menu?
2. Every tab as a panel, or a chosen few (Timer, Practice, Runs)?
3. Remember the layout per session or per category / profile?
