# I-1206, answers from the PC (2026-12-24, tester-2)

Questions: `I-1206-questions.md` at ba46d44b5. Run file: `e2e-hitC3`, v0.24.504's frozen Dev build, 36.0 s.

## Part A, from the run file

The runner stands at 650.0, 95.05, -693.0 the whole run (their own middle, not their feet). At 0 s they are 40 m above that place, moved there by the test to start the run; from 0.4 s on they are down.

- **A1.** The crow in question is actor 1. First time 0.469 s, no "gone", so it lasts to the run's end. It has **one** position key, at 0.469 s, and 44 other lines (turn, animation).
- **A2.** One key means it never moves: 649.889, 93.358, -691.565 at 5.3 s and at any other time. That is 1.4 m in front of the runner and 1.7 m below their middle, so on the ground at their feet.
  It is not frozen: its animation changes between two states at 4.4, 7.7, 8.8 and up to 35.8 s, as of a live bird that sits.
- **A3.** No `xl` line in the whole run, of any bird. The only look is the one in the actor's own line at 0.469 s: `2;2.50;char_crow 1=Crow;` (word for word the same as for the other two crows, which were flying).
- **A4.** Five birds: three crows, two red birds. The other two crows are gone at 6.7 and 7.2 s, the red birds at 3.1 and 19.3 s. At 5.26 s (run and replay both have a picture) they are 22 m and more away and not in
  front of the runner's camera or tiny, so the pictures do not settle them. Only actor 1 is near.

For (a), (b), (c): (c) falls away, the copy stands at its key and inside its track's time. It is (a) or (b): a live crow, switched on, sat there from the moment the runner came down. The look never said it was hidden.

## Part B

Not done yet: live, waits for the PC.
