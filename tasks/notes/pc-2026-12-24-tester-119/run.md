# v0.24.508 (T-2103), "tester-1", third session, 2026-12-24 from 17:50 UTC

Goes on from `pc-2026-12-24-tester-118/run.md` (branch claude/project-thread-bki98h): same install, scratchpad and tools. Dev build of 5952af4f4, saves folder 0 (slot list says ANONYMOUS, compared before each load), slot 1 borrowed, sends off, keys empty.

## Gate 4, frame time: PASS
WATCH of `e2e-hitC` at x1, free camera at 690,110,-693, 1920x1080, no other game. A fresh start for each pass, in the order below. 72 animals put down at once and 24 more before each of 4 windows of 4 s (the pool gives fewer); 20 to 37 of them in the camera's view, counted before and after each window by the same probe in both builds (`tools/g4s.py`, `Gv1.cs.txt`).
v0.24.507 = the Dev build of its tag (`t/dll/tag507`). `dev507` is an older one that calls itself v0.24.506: not used.

| Pass | Mean ms, four windows | Mean | Worst frame |
|---|---|---|---|
| 507 a | 3.38 3.87 3.81 4.02 | 3.77 | 10, once 43 |
| 508 b | 3.38 3.97 3.95 3.99 | 3.82 | 10, once 38 |
| 508 c | 3.49 4.31 4.39 4.35 | 4.14 | 14 |
| 507 b | 3.48 3.80 3.64 3.91 | 3.71 | 11 |

- v0.24.508 is 0.24 ms a frame slower on average (3.98 against 3.74); its slower pass against 507's faster one: 0.43. The limit is 0.5. The two 508 passes differ by 0.32 between themselves, so the size of the difference is not sure. 507's second pass also had fewer animals in view (20 to 27, the others 23 to 37).
- Memory made: 0.3 to 2.3 kB a frame in both (it includes the bridge's own share).
- Pictures `shots/g4-pair.jpg`: 507 above, the animals drawn; 508 below, none.
- An earlier pass of 508 with the old script (animals growing from 12 to 40): 2.85 to 4.16 ms, not in the table.
