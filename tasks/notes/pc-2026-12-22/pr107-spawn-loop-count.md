# "the game's spawn loop is NOT running", counted (PR 107), 2026-12-22

The whole session cannot be counted: the plugin keeps the last few logs, and those from before 23:41 UTC are gone.
In what is left of it (four logs, 23:41 to 23:52): **1 of 34 restores** logged the line (33 "Savestate after restoring" lines).

| Log | Restores | With the line |
|---|---|---|
| 23-41-59 | 1 | 1 (the first and only restart after that launch, `yv-surf`, "1 removed family still listed") |
| 23-44-07 | 9 | 0 |
| 23-46-57 | 1 | 0 |
| 23-48-21 | 23 | 0 |

Also 0 of the 8 restores kept in `pr107-frames-surface.txt` and `pr107-frames-cave.txt` (some may be the same ones).
