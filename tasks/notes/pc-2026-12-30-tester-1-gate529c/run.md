# The gate of v0.24.529, its last parts. "tester-1", 2026-12-30, from 06:53 UTC

Dev build of 531bb2809 (it calls itself v0.24.528), main install, `alone` held, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load,
slot 1 of saves folder 0 (a copy of its slot 5). For comparison v0.24.528's Dev build, made here from 889bc2f61.

## Round 7 `--alone --only 1 2`: 12 pass, 1 FAIL (2d, waived)

- 2e 109 hitches in the log and on the site; 2f 3 frames of 200 ms and more, 0 long frames with no row.
- 2d 204 ms: a garbage collection (`GC x1 (GC frames 204 ms avg, 204 max)`, overlay tick 5.27 ms at the most in those 30 s). It was 39 on v0.24.528 and 130 on 0ba55c948.
- 1b 23 ms.

```
Finish frame: 22.7 ms (scripts 1.5, physics 15.7, drawing 5.6; ours 16.5); before it the longest 9.5 ms; after it the longest 6.1 ms; the card was prepared.
Finish frame: 26.4 ms (scripts 2.1, physics 21.9, drawing 2.7; ours 21.1); before it the longest 10.7 ms; after it the longest 8.7 ms; the card was prepared.
Upload: performance summary of 'e2e-r7-sent': 109 hitch(es) (over 2.5x the median, 4.0 ms or more above it), 0 load(s), GC x7.
Upload: 20261230_070615_000_e2e-r7-sent.foseg.fpk sent packed, 5238 KB as 481 KB.
Upload: 20261230_070615_000_e2e-r7-sent.foseg.fpk -> 1 new, 0 already on the site.
```
