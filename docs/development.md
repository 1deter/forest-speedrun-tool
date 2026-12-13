# Development

Moved out of the README (author, 2026-12-01: the README is for runners).

## Contributing data

Practice spots, segments and the 100% checklist are **plain text files** in
`BepInEx/config/ForestOverlay/`, so a set can be shared as a file and reviewed
as a diff. Everything is also editable in game — the files exist for sharing,
not as the interface.

The 100% list lives in [`collectibles/`](../collectibles/), embedded in the
DLL and written to the config folder on startup, so the plugin file is the
whole install. (The shared `locations/` spot files, contributed by pull
request, went on 2026-12-12: the author, nobody sends spots that way.)

Segment ids are the comparison key, so they are author-namespaced and stable:
`deter/route.plane-to-cave5`. Renaming one orphans every time recorded against
it.

## Build

```bash
dotnet build -c Release -p:ForestManagedPath="<path>\TheForest_Data\Managed"
dotnet test tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj
```

The build makes two files in `bin/<Config>/net35/`: the run file
`ForestOverlay.dll` and the practice file `ForestOverlay.Practice.dll`
(T-0474). Or `./scripts/deploy.ps1` to build and install both in one step
(the Dev build: Release plus the test bridge, probes, dumpers, dev
profilers and the Developer tab, `dotnet build -c Dev`; `-Release`
installs the runners' build, `-NoPractice` the run file alone -
docs/areas/plugin.md *Build*).

Builds without the game installed (CI does exactly that) using a stubbed
UnityEngine assembly. No game files are in this repository, and
`Assembly-CSharp.dll` is never referenced — all game types are reached by
reflection.

## Dev tools

[`CLAUDE.md`](../CLAUDE.md) — the agents' router: hard rules, commands, layout and a map of `docs/` (area docs in `docs/areas/`, decisions in `docs/decisions.md`, open work in `docs/tasks.md`).
[`docs/game-notes.md`](game-notes.md) — confirmed game internals.

`tools/ILScan` is an offline IL query tool over the game assembly; it answers
behavioural questions ("what writes this every frame?") that the in-game
reflection dump cannot.

`tools/BridgeMcp` is an MCP server (registered in `.mcp.json`) over the
plugin's live test bridge (in the plugin's Dev build only): it lets a Claude Code session inspect and drive the
running game, take screenshots, search the logs, restart / update the game and
talk to the QA team's Discord channel. Dev-time only, never shipped.
