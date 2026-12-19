# Tests (`tests/`)

Loaded by itself when work touches `tests/`. Run:
`dotnet test tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj`.

`src/Data` comes in as one project reference (`src/Data/ForestOverlay.Data.csproj`,
netstandard2.0, T-0477); the few files from `src/Game`, `patcher/` and
`tools/BridgeMcp` are still **linked into** the test project. Both compile
against a tiny `UnityEngine` shim (`tests/.../UnityShim.cs`, also in the Data
project). BepInEx's stub is not used:
its method bodies are empty, so `Vector3.Distance` would return 0.

The shim implements `Vector3`, `Vector2`, `Mathf` only. **If it ever needs
`Quaternion` or `Transform`, that means the code under test is not pure and
should be refactored — not that the shim should grow.** Only pure files can be
in `src/Data` or linked; anything touching MonoBehaviour or reflection into the game cannot
(`Data/DumpText` reflects over plain objects by name - its tests pass
stand-in types). The
filesystem exceptions are `patcher/PendingSwap.cs` and `Data/SafeFile.cs`,
tested against real temp folders because they are the code that can break
an install or a runner's spot file.

xUnit runs test classes in parallel: a reused static buffer in `src/Data`
races between them and fails at random (T-0946, ClockText). Make it a lazy
`[ThreadStatic]` (`ItemSearch._scratch`, `ClockText._buffer`), not a test collection.
