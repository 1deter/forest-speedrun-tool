# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 18:40 UTC

Follows `pc-2026-12-24aa-tester2/run.md` (claude/project-thread-bfiuh1, 194a72025). Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off.
Scripts: `C:\ForestCopies\t80\tools`; the new ones are in `tools/` here. The checkout used is still `cool-morse-685aae`.

## Gate 6, the rest: PASS

Both files in, spot runs, no other game up, nothing placed in the save before. `p6.py stairs|wall|ten`.

| Case | Start | Dearest frame |
|---|---|---|
| a: stairs first, then a wall of 6 | the game started fresh | 0.10 ms after the stairs, 0.14 ms at the end |
| b: a wall of 6 first, then stairs | the game started fresh | 0.15 ms after the wall, the same at the end |
| d: a wall of 10 in one go (144 m) | the save loaded anew, the game not restarted | 0.16 ms, 10 pieces, each with its size line |

`ready to read one in 3.6 ms` / `3.8 ms` once in each start, no `getting ready to read one failed`, no exception.
