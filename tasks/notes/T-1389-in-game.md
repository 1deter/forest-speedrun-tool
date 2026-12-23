# In-game check: a key let go right at the auto-restart (T-1389)

Uploads off. Real keys. Spot starting on the first input, auto-restart on.

1. As tester-1's series at 589203dd: press W before the finish, let go 1.40 to
   1.60 s after the press in small steps, 24 tries or more. Each ends in one of two
   ways: WAITING shows, time scale 0, clock 0, he cannot walk; or the clock runs
   from his first movement. Never: hold ended (Input) with the clock at 0.
2. After a try that waits: tap W, the clock starts at the tap.
3. The same with F7, W let go within a few frames of the key; and with a spot whose
   spawn is under 2 m from where he stands at the restart.
4. W held through the restart: the clock starts, once.
5. Checkpoint restart: held, and the first input goes on from the stored time.
6. WATCH a run from the wait, Esc with a key down, let go at once: he waits still.
