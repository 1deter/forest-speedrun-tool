# Test plan rounds, continued: PC, tester-2, 2026-12-25 (third session)

Commit c54e13660 (v0.24.511), Dev build, game copy 2, slot 5, saves folder 0 (Steam closed). Goes on from
`pc-2026-12-25b-tester2/run.md`.

## Played

### 53: all five pages read, 1 to 4 in one go, 5 after a fix

No "no frame was written", nothing cut, nothing over another text, no line through a text, at any size. At 1920x1080
nothing failed. Every one of the 19 FAIL lines is at 768 lines high and has one cause, the smallest text:
- the ESC in its box is 10.6 px and the band titles (PRACTICE AND RUNS, MOVE ...) 9.6 px, on every page. The pictures show
  it: small, but readable. The 11 px come from docs/ux.md check 50, which is about key hints, so whether band titles have to
  keep to it is a design question. Until that is settled, the other pages would fail the same way at this size.
- 5a NOT READ at first: `open views world` can't be typed, "Nothing after tab". A fault of the tool, small: the typed line
  knows the pages of SETTINGS but not those of VIEWS (the VIEWS tab names no pages to it). The step types `open views` now, and WORLD is
  the page it opens on. RUN LINES and REPLAY can't be reached this way.
- By eye, KEYS scrolled to its end (1h, 1-34): the left column starts with "Undo split" and no band over it, while every
  other cut section repeats its band (TIMER is missing). The two columns start 8 px apart there. Small fault of the tool.
- 5b can't be judged beside its mock: the mock has Colliders and Triggers on, with the lists and the preview; the page was
  read with both off. Script: switch both on first. Its rows stand 14 px lower than in the mock.
- 4b: the mock has item caps, the page none; the rows that both have look the same.
- 2b, 3b: right apart from what `since` names. The small choices (KEEP, SKIP, RESPAWN ...) are 2.6 px larger than in the
  mocks, ESC 2.9 px.
- The second start of the game stopped with "game threw NullReferenceException" (`round53/log-part-start.txt`); the same
  command worked right after.

No task closed: the narrow size fails on each.
