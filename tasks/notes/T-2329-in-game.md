# T-2329 in game: what hit the runner, by name

The practice file in, the bridge for the enemies, the local site only.

1. A spot run in which a cannibal hits you, then one of the mutants (armsy, virginia, cowman or a baby). The log:
   `Game event: hit-by-enemy (regularMale)`, for the mutant its own kind (`creepySpiderLady`, `creepyFat`, `creepyBaby`,
   `creepyArmsy`; if Megan hits you anywhere, write down her word). The line is written once in 2 s, so leave a pause between them.
2. The run's file: each `e|...|hit|...` line ends with that kind, not empty.
3. WATCH it, ACTIONS on: `HIT BY CANNIBAL`, `HIT BY VIRGINIA` and so on in the bar and the list, the
   label at the place `Hit by an enemy: Cannibal`. Hits by an armsy and a cannibal stand apart;
   hits by two kinds of cannibal within 10 s are one mark with a count (`HIT BY CANNIBAL ×2`).
4. The run's page on the local site: `Hit by an enemy: Cannibal`.
5. The same with the run file alone (an official run): steps 2 and 4 again, and the attempt's timeline
   says `Hit by an enemy: 2 hits (Cannibal)`.
6. Pairs of hits at one moment (42 marks in two runs of T-2310's test, many in pairs): read `Stats.Health` around such a pair, no armour on.
   Expected from the game's code: it falls twice, so both marks are right. If it falls once, say so: that is a fault to fix.
7. A spot whose split is `Hit by an enemy` still splits at the hit, once a hit.
8. An older run (hits without a kind) still says `HIT BY AN ENEMY`.
