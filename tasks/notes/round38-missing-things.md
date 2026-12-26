# Round 38: the lines of the things its replays miss

Read on 2026-12-26 from the last tester's worktree (commit 46c22ede5). Two plays: `030850` (whole round) and `040637` (steps 2b, 2l and 3 again). Lines are as the round wrote them. Search is case-sensitive, as asked; `flareGunHeld` (the gun on the rack) is in part 2.

## 1. Lines per file

`-` = none.

### round38-20261226-030850

| file | Stick_High | Sapling5_Cut | FlareGun | StickHeld |
|---|---|---|---|---|
| run-among-hurt.txt | - | 2 | - | 14 |
| run-among-repaired.txt | - | 2 | - | 14 |
| run-among-whole.txt | - | 2 | - | 14 |
| run-back.txt | - | - | - | 10 |
| run-base-one-less.txt | - | 2 | - | 133 |
| run-base.txt | - | 2 | - | 147 |
| run-cabin-hurt.txt | - | - | - | 3 |
| run-cabin-repaired.txt | - | - | - | 3 |
| run-cabin-whole.txt | - | - | - | 3 |
| run-dock-hurt.txt | - | - | - | 1 |
| run-dock-repaired.txt | - | - | - | 1 |
| run-dock-whole.txt | - | - | - | 1 |
| run-floats.txt | - | - | - | 4 |
| run-foundation-hurt.txt | - | - | - | 10 |
| run-foundation-repaired.txt | - | - | - | 10 |
| run-foundation-whole.txt | - | - | - | 10 |
| run-gone-again.txt | - | - | 2 | - |
| run-gone.txt | - | - | 2 | - |
| run-raft-hit.txt | - | - | - | 4 |
| run-raft-mended.txt | - | - | - | 4 |
| run-rowed.txt | - | - | - | 5 |
| run-stands.txt | - | - | - | 10 |
| run-trap-again.txt | - | - | - | 12 |
| run-trap-set.txt | - | - | - | 12 |
| run-trap-sprung.txt | - | - | - | 12 |
| run-trap-twice.txt | - | - | - | 12 |
| replay-back.txt | - | - | - | 10 |
| replay-base-one-less.txt | - | - | - | 133 |
| replay-base.txt | - | - | - | 147 |
| replay-floats.txt | - | - | - | 4 |
| replay-gone-again.txt | - | - | - | - |
| replay-gone.txt | - | - | - | - |
| replay-raft-hit.txt | - | - | - | 4 |
| replay-raft-mended.txt | - | - | - | 4 |
| replay-rowed.txt | - | - | - | 3 |
| replay-stands.txt | - | - | - | 10 |
| replay-trap-set.txt | - | - | - | 12 |
| replay-trap-sprung.txt | - | - | - | 12 |

### round38-20261226-040637

| file | Stick_High | Sapling5_Cut | FlareGun | StickHeld |
|---|---|---|---|---|
| run-among-hurt.txt | - | 2 | - | 14 |
| run-among-repaired.txt | - | 2 | - | 14 |
| run-among-whole.txt | - | 2 | - | 14 |
| run-back.txt | - | - | - | 10 |
| run-base-one-less.txt | - | 2 | - | 133 |
| run-base.txt | - | 2 | - | 147 |
| run-floats.txt | - | - | - | 4 |
| run-gone-again.txt | - | - | 2 | - |
| run-gone.txt | - | - | 2 | - |
| run-raft-hit.txt | - | - | - | 4 |
| run-raft-mended.txt | - | - | - | 4 |
| run-rowed.txt | - | - | - | 5 |
| run-stands.txt | - | - | - | 10 |
| replay-back.txt | - | - | - | 10 |
| replay-base-one-less.txt | - | - | - | 133 |
| replay-base.txt | - | - | - | 147 |
| replay-floats.txt | - | - | - | 4 |
| replay-gone-again.txt | - | - | - | - |
| replay-gone.txt | - | - | - | - |
| replay-raft-hit.txt | - | - | - | 4 |
| replay-raft-mended.txt | - | - | - | 4 |
| replay-rowed.txt | - | - | - | 3 |
| replay-stands.txt | - | - | - | 10 |

### The lines

Each different line once, then the files that hold it (xN: N times in that file).

#### round38-20261226-030850

In run-among-hurt.txt, run-among-repaired.txt, run-among-whole.txt, run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickPickUp|617.6321|98.5106|-724.6785|-0.0113|-0.604|-0.7844|-0.1404|1|1|1|28|0|Sapling5_Cut(Clone)
mesh|polySurface1|1083|StickPickUp|617.9976|98.4233|-724.6517|-0.5405|-0.3054|-0.5596|-0.549|1|1|1|28|0|Sapling5_Cut(Clone)
```

In run-among-hurt.txt:

```
mesh|polySurface1|1083|StickHeld|614.5964|100.7944|-724.7123|-0.0055|-0.7456|-0.3304|-0.5787|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.6872|100.6774|-723.3603|-0.2886|-0.9474|-0.076|0.1156|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9146|100.5424|-723.4521|0.2696|-0.9579|-0.0352|-0.0925|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7508|100.7059|-724.035|0.2017|-0.9594|-0.1641|-0.1093|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1962|100.8388|-724.9418|0.2454|-0.9574|-0.0815|-0.1286|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0993|100.7392|-722.7958|0.207|-0.9583|-0.1565|-0.1197|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3564|100.7106|-723.1945|-0.2623|-0.9294|0.1837|-0.1835|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4713|100.9025|-722.5354|-0.2992|-0.9079|0.087|-0.2802|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3967|100.7067|-723.806|-0.2935|-0.9074|0.0982|-0.2843|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1024|101.2441|-724.8546|-0.0613|-0.7998|-0.5971|0.0083|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4675|100.6133|-724.4963|-0.2638|-0.5834|0.1416|-0.755|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0767|100.4933|-721.9789|0.2246|-0.9735|0.0241|-0.0372|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2105|100.6677|-721.8852|-0.3698|-0.9214|0.0025|0.1196|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.9163|100.8549|-724.9201|-0.2938|-0.9408|-0.1337|0.1031|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-among-repaired.txt, run-among-whole.txt, run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickHeld|614.5964|100.7944|-724.7123|-0.0028|-0.7503|-0.3304|-0.5726|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.6872|100.6774|-723.3603|-0.2871|-0.947|-0.0708|0.1253|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9146|100.5424|-723.4521|0.2699|-0.9586|-0.033|-0.0846|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7508|100.7059|-724.035|0.2008|-0.9608|-0.1559|-0.111|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1962|100.8388|-724.9418|0.2449|-0.959|-0.072|-0.1229|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0993|100.7392|-722.7958|0.2008|-0.9608|-0.1559|-0.111|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3564|100.7106|-723.1945|-0.2637|-0.928|0.1907|-0.1815|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4713|100.9025|-722.5354|-0.3013|-0.9073|0.0936|-0.278|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3967|100.7067|-723.806|-0.3013|-0.9073|0.0936|-0.278|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1024|101.2441|-724.8546|-0.0674|-0.8039|-0.5908|0.0134|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4675|100.6133|-724.4963|-0.2694|-0.5872|0.1337|-0.7515|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0767|100.4933|-721.9789|0.2176|-0.975|0.0238|-0.0374|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2105|100.6677|-721.8852|-0.3761|-0.918|0.0008|0.1259|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.9163|100.8549|-724.9201|-0.2993|-0.9387|-0.1278|0.1139|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-back.txt, run-foundation-hurt.txt, run-foundation-repaired.txt, run-foundation-whole.txt, run-stands.txt, run-trap-again.txt, run-trap-set.txt, run-trap-sprung.txt, run-trap-twice.txt:

```
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

In run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickHeld|641.668|98.3623|-737.4055|-0.2825|-0.9499|-0.0551|0.1217|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3369|98.3961|-737.2404|-0.2544|-0.9268|0.204|-0.1865|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.4495|98.6099|-736.5878|-0.2906|-0.9079|0.1059|-0.283|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3768|98.3738|-737.8516|-0.2906|-0.9079|0.1059|-0.283|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.1923|98.3918|-735.9303|-0.3717|-0.9204|0.016|0.1204|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.6677|101.4893|-738.7501|-0.0158|-0.7561|-0.3085|-0.577|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7667|101.445|-737.3883|-0.3112|-0.9401|-0.0621|0.1246|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9854|101.2497|-737.4872|0.2477|-0.9654|-0.0217|-0.0782|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.8241|101.4082|-738.0723|0.1783|-0.9674|-0.1436|-0.1083|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.2681|101.5477|-738.9771|0.2231|-0.9658|-0.0596|-0.1177|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1853|101.4516|-736.8369|0.1783|-0.9674|-0.1436|-0.1083|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4393|101.4975|-737.2205|-0.2829|-0.9201|0.2063|-0.1757|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5693|101.6979|-736.5668|-0.3193|-0.9|0.1114|-0.275|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4737|101.4785|-737.8321|-0.3193|-0.9|0.1114|-0.275|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.1945|101.9588|-738.8981|-0.0893|-0.8084|-0.5818|0.0021|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5336|101.367|-738.5208|-0.2745|-0.5824|0.1591|-0.7484|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1586|101.2248|-736.0147|0.1948|-0.9798|0.0344|-0.0301|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3037|101.49|-735.9094|-0.3992|-0.9082|0.0094|0.1257|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9894|101.5776|-738.9534|-0.3234|-0.9321|-0.119|0.1116|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.6133|104.9955|-738.7556|-0.0006|-0.7559|-0.3165|-0.5731|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.7088|104.9269|-737.3972|-0.295|-0.9458|-0.0581|0.1229|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9339|104.7736|-737.4902|0.2647|-0.9609|-0.02|-0.0791|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7696|104.9233|-738.0768|0.1957|-0.9643|-0.1426|-0.1072|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.2128|105.0388|-738.9846|0.2402|-0.9617|-0.0587|-0.118|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.1241|104.9857|-736.8403|0.1957|-0.9643|-0.1426|-0.1072|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3792|104.9689|-737.2309|-0.2668|-0.924|0.205|-0.1818|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4995|105.1771|-736.5778|-0.3031|-0.9046|0.1084|-0.2796|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4166|104.9479|-737.8423|-0.3031|-0.9046|0.1084|-0.2796|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1246|105.4475|-738.908|-0.074|-0.8114|-0.5797|0.0104|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4832|104.835|-738.5301|-0.2627|-0.5852|0.147|-0.753|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.1019|104.7624|-736.017|0.2118|-0.9761|0.0368|-0.0322|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2385|104.9634|-735.9203|-0.3837|-0.9152|0.0132|0.1227|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.9332|105.0591|-738.9621|-0.3072|-0.9381|-0.1152|0.111|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6193|105.8307|-738.7926|0.0007|-0.7588|-0.3091|-0.5733|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.7175|105.7881|-737.4313|-0.2992|-0.945|-0.0513|0.1217|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.9413|105.6252|-737.5248|0.2621|-0.962|-0.013|-0.0762|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.7767|105.7674|-738.1132|0.1931|-0.9661|-0.1354|-0.1052|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.2186|105.8734|-739.0213|0.2378|-0.9631|-0.0516|-0.1153|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.1344|105.8454|-736.8785|0.1931|-0.9661|-0.1354|-0.1052|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3885|105.8347|-737.265|-0.2683|-0.9218|0.2127|-0.182|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.5117|106.0516|-736.6152|-0.304|-0.903|0.1163|-0.2804|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4244|105.8045|-737.876|-0.304|-0.903|0.1163|-0.2804|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.1333|106.2837|-738.9505|-0.0775|-0.8153|-0.5738|0.0088|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4887|105.6811|-738.5623|-0.2589|-0.5841|0.1541|-0.7537|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.1127|105.6343|-736.052|0.2088|-0.9765|0.0438|-0.0294|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2509|105.8493|-735.9542|-0.3876|-0.9136|0.0199|0.121|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.9391|105.8959|-738.9985|-0.3113|-0.9378|-0.1084|0.1094|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.4681|96.2728|-724.8309|0.0497|-0.7609|-0.3232|-0.5605|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.561|96.1898|-723.475|-0.2542|-0.9599|-0.0296|0.1147|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.7958|96.1449|-723.5545|0.3104|-0.9476|0.0016|-0.0748|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.624|96.2494|-724.1486|0.2428|-0.9572|-0.1222|-0.099|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.0675|96.2677|-725.0637|0.2872|-0.9505|-0.0389|-0.1124|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.9598|96.4058|-722.9153|0.2428|-0.9572|-0.1222|-0.099|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.2274|96.2096|-723.3127|-0.2202|-0.9291|0.2188|-0.201|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3221|96.4604|-722.6705|-0.2546|-0.9135|0.1172|-0.295|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.2723|96.1616|-723.9221|-0.2546|-0.9135|0.1172|-0.295|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.9417|96.6699|-725.0084|-0.035|-0.8283|-0.5582|0.0322|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3553|96.0209|-724.6029|-0.217|-0.5901|0.1262|-0.7673|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.9504|96.223|-722.0818|0.2569|-0.964|0.0607|-0.0319|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.0756|96.2569|-722.0043|-0.3444|-0.9316|0.0406|0.109|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.787|96.2634|-725.0436|-0.2662|-0.9542|-0.0873|0.105|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.5341|102.9486|-724.6609|0.0058|-0.7436|-0.3513|-0.5689|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.6203|102.761|-723.32|-0.2666|-0.952|-0.0817|0.1266|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.8527|102.6766|-723.4049|0.2876|-0.9523|-0.0459|-0.0912|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6869|102.8486|-723.9849|0.2187|-0.9541|-0.1697|-0.1143|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.1343|102.9832|-724.8926|0.2624|-0.9525|-0.0858|-0.1284|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.0247|102.8632|-722.7422|0.2187|-0.9541|-0.1697|-0.1143|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2872|102.7769|-723.1562|-0.2485|-0.9346|0.1741|-0.1854|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3896|102.956|-722.4915|-0.2874|-0.913|0.0752|-0.2795|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3321|102.7905|-723.7672|-0.2874|-0.913|0.0752|-0.2795|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.024|103.3822|-724.7958|-0.0491|-0.7974|-0.601|0.0227|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4117|102.718|-724.4591|-0.268|-0.5911|0.1102|-0.7528|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.0056|102.5956|-721.9322|0.236|-0.9707|0.0113|-0.0445|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.1334|102.6944|-721.8497|-0.3564|-0.9256|-0.0101|0.127|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.8538|102.9878|-724.8727|-0.2789|-0.9431|-0.1389|0.1165|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.473|95.0417|-710.8868|0.058|-0.7665|-0.3106|-0.5592|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5681|95.0038|-709.5274|-0.2566|-0.96|-0.0139|0.1113|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.8027|94.9549|-709.6074|0.3111|-0.9477|0.0167|-0.0689|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.63|95.0403|-710.2043|0.2437|-0.9593|-0.1069|-0.0943|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.0719|95.0296|-711.1186|0.2883|-0.9512|-0.0237|-0.107|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.968|95.2362|-708.9773|0.2437|-0.9593|-0.1069|-0.0943|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2347|95.0293|-709.3652|-0.2173|-0.9255|0.2342|-0.2036|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3308|95.3007|-708.7316|-0.2502|-0.9116|0.1324|-0.2982|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2786|94.9615|-709.9727|-0.2502|-0.9116|0.1324|-0.2982|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9466|95.4335|-711.0761|-0.0365|-0.8372|-0.5447|0.032|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3603|94.7987|-710.6489|-0.2048|-0.5885|0.1364|-0.7702|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9599|95.0804|-708.1383|0.2569|-0.9631|0.0761|-0.0269|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.0853|95.1192|-708.0587|-0.3466|-0.9305|0.0559|0.1042|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7914|95.0263|-711.0979|-0.2685|-0.9552|-0.0717|0.1015|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.5284|96.6439|-710.764|0.0224|-0.7542|-0.331|-0.5667|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.6196|96.5297|-709.4115|-0.2688|-0.9541|-0.0542|0.1208|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.8519|96.444|-709.4958|0.2914|-0.9529|-0.0197|-0.0814|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.6837|96.5826|-710.084|0.2229|-0.9584|-0.1432|-0.1062|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1277|96.6643|-710.9958|0.2671|-0.9544|-0.0595|-0.1192|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0256|96.6683|-708.8454|0.2229|-0.9584|-0.1432|-0.1062|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.287|96.5539|-709.2477|-0.2416|-0.93|0.2005|-0.191|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3911|96.7704|-708.5945|-0.2779|-0.9114|0.1011|-0.286|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3298|96.5331|-709.8586|-0.2779|-0.9114|0.1011|-0.286|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.0165|97.0678|-710.9213|-0.0496|-0.8141|-0.5782|0.0235|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4073|96.4219|-710.5457|-0.2457|-0.5894|0.1263|-0.7592|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0101|96.4466|-708.0215|0.2386|-0.9697|0.0382|-0.0362|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.1379|96.5447|-707.9381|-0.3585|-0.9258|0.0168|0.1185|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.8472|96.6692|-710.9753|-0.2809|-0.9468|-0.1116|0.1104|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.479|98.3892|-710.6973|0.0264|-0.7464|-0.3524|-0.564|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.5666|98.2011|-709.3555|-0.251|-0.9577|-0.0687|0.123|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.8015|98.1583|-709.4341|0.3055|-0.9473|-0.0357|-0.0889|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6323|98.3107|-710.0185|0.2372|-0.9518|-0.16|-0.1106|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.0792|98.4043|-710.9311|0.2808|-0.9484|-0.0763|-0.1256|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.964|98.3665|-708.7755|0.2372|-0.9518|-0.16|-0.1106|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2325|98.209|-709.1933|-0.2301|-0.9364|0.1813|-0.1932|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3256|98.4072|-708.5327|-0.268|-0.9165|0.0805|-0.2859|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2795|98.2098|-709.8043|-0.268|-0.9165|0.0805|-0.2859|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.9545|98.8012|-710.8441|-0.0341|-0.8052|-0.5911|0.0312|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3646|98.1239|-710.494|-0.2489|-0.5929|0.1034|-0.7588|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.9509|98.1174|-707.9594|0.2536|-0.966|0.0225|-0.0438|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.076|98.1519|-707.8857|-0.3414|-0.9321|0.0024|0.1212|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.7986|98.3994|-710.9124|-0.2633|-0.9496|-0.1262|0.1138|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|DryingRack_LOD2|1402|StickHeld_Stippling|622.1228|96.4751|-719.4286|0.1266|0|-0.0822|0.9885|1|1|1|13|0|DryingRackLiteBuilt(Clone)
mesh|WeaponRack_LOD2|2840|StickHeld_Stippling|639.9755|92.9933|-713.7755|0.0279|0|-0.0123|0.9995|1|1|1|13|0|WeaponRackBuilt(Clone)
```

In run-base.txt:

```
mesh|polySurface1|1083|StickHeld|628.627|97.997|-724.7793|0.0003|-0.7591|-0.308|-0.5735|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7256|97.958|-723.4177|-0.3002|-0.9447|-0.0507|0.1216|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9491|97.7925|-723.5115|0.2611|-0.9622|-0.0124|-0.0758|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.7845|97.9343|-724.0999|0.1921|-0.9664|-0.1347|-0.105|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.2263|98.0402|-725.0079|0.2369|-0.9634|-0.0509|-0.115|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1429|98.0132|-722.8655|0.1921|-0.9664|-0.1347|-0.105|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3969|98.0055|-723.2513|-0.2691|-0.9214|0.2135|-0.1818|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5207|98.223|-722.6019|-0.3047|-0.9027|0.1172|-0.2803|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4324|97.9745|-723.8623|-0.3047|-0.9027|0.1172|-0.2803|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.1418|98.4508|-724.9376|-0.0784|-0.8156|-0.5732|0.0084|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4962|97.85|-724.5484|-0.259|-0.5838|0.1553|-0.7536|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.121|97.8032|-722.0386|0.2078|-0.9767|0.0444|-0.029|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2597|98.0221|-721.9404|-0.3886|-0.9132|0.0205|0.1209|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9469|98.0633|-724.985|-0.3123|-0.9375|-0.1078|0.1093|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-cabin-hurt.txt, run-cabin-repaired.txt, run-cabin-whole.txt:

```
mesh|default|376|StickHeld|622.1516|97.8367|-716.6893|0.0652|0.0472|-0.2054|0.9754|1.5|2.7149|1.5|0|0|DryingRackLiteBuilt(Clone)
mesh|default|376|StickHeld|622.7628|99.9173|-718.4832|-0.6118|0.0176|-0.0221|0.7905|1.5|2.7149|1.5|0|0|DryingRackLiteBuilt(Clone)
mesh|default|376|StickHeld|622.7109|97.7325|-716.7559|0.0404|-0.3389|0.0124|0.9399|1.5|2.7149|1.5|0|0|DryingRackLiteBuilt(Clone)
```

In run-dock-hurt.txt, run-dock-repaired.txt, run-dock-whole.txt:

```
mesh|ArmorMannequin_Lod2|9749|StickHeld_Stippling|662.0593|95.0404|-713.6844|0.0001|-0.0072|-0.0032|1|1|1|1|13|0|ArmorMannequinBuilt(Clone)
```

In run-floats.txt:

```
mesh|polySurface1|1083|StickHeld|692.6865|43.6465|-312.3711|-0.35|0.4972|0.6997|-0.3751|1|4.2584|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|692.4636|43.0836|-313.3116|0.0205|0.432|0.9016|0.0109|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|692.7339|43.2826|-314.2066|0.0038|0.0597|0.9536|-0.2951|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|691.8339|43.284|-314.2066|0.0008|-0.0023|0.9424|0.3345|1|1|1|28|0|RaftBuilt(Clone)
```

In run-gone-again.txt:

```
mesh||4|BillBoardFlareGunSheen|640.1963|91.8267|-714.0541|0.5064|-0.0858|0.8494|0.1215|0.9996|0.9996|0.9996|28|0|FlareGunEmpty(Clone)
mesh|default|4380|flareGunPickUp|640.5203|92.9905|-713.982|0.0153|0.0189|-0.7144|0.6993|1.13|1.13|1.13|28|0|FlareGunEmpty(Clone)
```

In run-gone.txt:

```
mesh||4|BillBoardFlareGunSheen|640.1901|91.8269|-714.0552|0.5057|-0.0859|0.8498|0.1214|0.9996|0.9996|0.9996|28|0|FlareGunEmpty(Clone)
mesh|default|4380|flareGunPickUp|640.5139|92.9908|-713.9826|0.0159|0.0184|-0.7143|0.6994|1.13|1.13|1.13|28|0|FlareGunEmpty(Clone)
```

In run-raft-hit.txt, run-raft-mended.txt:

```
mesh|polySurface1|1083|StickHeld|716.9385|43.6465|-270.969|-0.1435|0.3746|0.7691|-0.4977|1|4.2584|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|716.251|43.0836|-271.6483|0.2682|0.4183|0.861|-0.1086|1|1|1|28|0|RaftBuilt(Clone)
```

In run-raft-hit.txt, run-raft-mended.txt, run-rowed.txt:

```
mesh|polySurface1|1083|StickHeld|716.0059|43.2826|-272.5506|0.2666|-0.0239|0.9156|-0.3001|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|715.2427|43.284|-272.0735|0.2606|0.09|0.9056|0.3222|1|1|1|28|0|RaftBuilt(Clone)
```

In run-rowed.txt:

```
mesh|polySurface1|1083|StickHeld|716.2511|43.0836|-271.6483|0.2682|0.4183|0.861|-0.1086|1|1|1|28|0|RaftBuilt(Clone)
mesh|default|1481|StickHeld|715.4457|45.7095|-271.4213|0.8258|-0.3121|0.4199|-0.2108|1|1|1|0|1|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|717.969|41.6864|-272.2444|-0.2707|0.1663|-0.0363|-0.9475|1|4.2584|1|28|0|RaftBuilt(Clone)
```

In run-trap-again.txt, run-trap-sprung.txt, run-trap-twice.txt:

```
skinned|char_stick_geo_temp4|1082|StickHeld|636.3378|91.8468|-704.271|0|0|0|1|1.3889|1.4316|7.115|21|0|Trap_DeadfallBuilt(Clone)
skinned|char_stick_geo_temp2|1081|StickHeld|634.4062|94.2634|-704.3405|0|0|0|1|2.8666|5.9043|1.911|21|0|Trap_DeadfallBuilt(Clone)
```

In run-trap-set.txt:

```
skinned|char_stick_geo_temp4|1082|StickHeld|636.0236|93.4436|-704.0233|0|0|0|1|0.5527|1.2139|7.1237|21|0|Trap_DeadfallBuilt(Clone)
skinned|char_stick_geo_temp2|1081|StickHeld|635.8608|94.6155|-704.7656|0|0|0|1|0.7359|6.4493|1.0333|21|0|Trap_DeadfallBuilt(Clone)
```

In replay-back.txt, replay-stands.txt, replay-trap-set.txt, replay-trap-sprung.txt:

```
mesh|default|376|StickHeld|640.0753|93.8611|-713.1644|-0.1132|0.0154|0.1056|0.9878|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0045|94.1833|-713.8956|0.2998|-0.0033|-0.0115|0.9539|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|639.8844|93.9867|-712.8761|-0.1968|-0.1341|-0.1294|0.9626|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0108|94.4485|-713.9108|0.0198|0.0197|-0.7132|0.7004|2|2.5544|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|639.9911|93.6447|-714.5057|0.3598|0.3574|0.6227|-0.5959|2|2.2649|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|641.8595|94.2941|-714.2017|-0.1083|0.881|0.3|-0.3495|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|638.0079|94.3333|-713.2505|-0.2315|-0.5162|0.1349|0.8135|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0323|95.3386|-713.6436|0.1754|0.1761|-0.6826|0.6872|2|2.4477|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|638.1935|94.382|-714.1992|0.299|0.3585|0.1116|0.8773|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|641.9968|94.2354|-713.2133|-0.2681|0.0035|-0.0115|0.9633|2|2|2|21|0|ForestOverlay_Building
```

In replay-base-one-less.txt, replay-base.txt:

```
mesh|polySurface1|1083|StickHeld|613.9158|100.8547|-724.9201|0.2998|0.9385|0.1281|-0.1136|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.2111|100.6698|-721.8853|0.3763|0.9179|-0.0005|-0.1259|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0772|100.4944|-721.9796|-0.217|0.9752|-0.0241|0.037|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4675|100.6134|-724.4965|0.2694|0.5874|-0.1342|0.7513|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1028|101.2436|-724.8547|0.0677|0.8039|0.5908|-0.0138|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3969|100.7077|-723.8055|0.3013|0.9072|-0.0939|0.2781|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4715|100.9034|-722.5358|0.3013|0.9072|-0.0939|0.2781|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3561|100.7119|-723.194|0.2639|0.9279|-0.1908|0.1815|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0998|100.7392|-722.7964|-0.2006|0.9608|0.1559|0.1106|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1957|100.8385|-724.9426|-0.2447|0.9592|0.0715|0.1225|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.7508|100.7056|-724.0357|-0.2006|0.9608|0.1559|0.1106|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.9146|100.543|-723.4526|-0.2695|0.9587|0.0333|0.0841|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.6873|100.678|-723.3609|0.2877|0.9469|0.0705|-0.1251|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.596|100.7946|-724.7127|0.0028|0.7505|0.33|0.5726|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.5342|102.948|-724.6616|-0.0059|0.7438|0.3508|0.5689|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.6208|102.7609|-723.3209|0.2671|0.9519|0.0813|-0.1264|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.8531|102.6767|-723.4057|-0.2874|0.9524|0.0461|0.0907|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.6874|102.8477|-723.9858|-0.2187|0.9542|0.1696|0.1138|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.1342|102.982|-724.8936|-0.2623|0.9527|0.0852|0.128|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.0256|102.8631|-722.7431|-0.2187|0.9542|0.1696|0.1138|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2874|102.7775|-723.1561|0.2486|0.9346|-0.1742|0.1855|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3902|102.9564|-722.4921|0.2872|0.913|-0.0755|0.2796|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3328|102.7906|-723.7671|0.2872|0.913|-0.0755|0.2796|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.0247|103.3807|-724.7963|0.0494|0.7975|0.6009|-0.0231|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4122|102.717|-724.4596|0.2679|0.5913|-0.1107|0.7526|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.0066|102.5963|-721.9321|-0.2356|0.9708|-0.0117|0.0441|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.1344|102.696|-721.8501|0.3565|0.9256|0.0103|-0.127|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.8537|102.9866|-724.8731|0.2792|0.943|0.1391|-0.1162|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.6189|105.8308|-738.7928|-0.0008|0.759|0.3086|0.5733|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.7174|105.7884|-737.4308|0.2996|0.9449|0.0509|-0.1214|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9412|105.6258|-737.5242|-0.2618|0.9621|0.0132|0.0756|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.7766|105.7672|-738.1136|-0.1931|0.9662|0.1353|0.1047|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.2191|105.8735|-739.0216|-0.2377|0.9632|0.0509|0.1149|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.1348|105.8459|-736.8789|-0.1931|0.9662|0.1353|0.1047|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3882|105.836|-737.2645|0.2684|0.9217|-0.2128|0.1821|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.5118|106.0526|-736.6155|0.3038|0.903|-0.1165|0.2805|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4246|105.8054|-737.8755|0.3038|0.903|-0.1165|0.2805|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.1334|106.2829|-738.9505|0.0777|0.8153|0.5737|-0.0092|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4888|105.6818|-738.562|0.2588|0.5842|-0.1546|0.7535|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.1131|105.6358|-736.0514|-0.2083|0.9766|-0.0442|0.029|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2515|105.8516|-735.9542|0.3877|0.9136|-0.0198|-0.1209|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.9385|105.8954|-738.9984|0.3116|0.9377|0.1085|-0.1091|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.6128|104.9959|-738.7557|0.0004|0.7558|0.3169|0.573|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.7083|104.925|-737.3979|0.2949|0.9458|0.0584|-0.1228|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.9335|104.773|-737.4899|-0.2649|0.9608|0.0209|0.0789|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.7693|104.9226|-738.0773|-0.1961|0.9641|0.1432|0.1069|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.2121|105.0385|-738.9852|-0.2405|0.9617|0.0588|0.1178|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.1238|104.9842|-736.8406|-0.1961|0.9641|0.1432|0.1069|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3783|104.9671|-737.2308|0.2666|0.9242|-0.2044|0.182|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4986|105.1742|-736.5781|0.3027|0.9047|-0.1078|0.2797|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4164|104.9465|-737.8421|0.3027|0.9047|-0.1078|0.2797|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1242|105.4467|-738.9075|0.0738|0.811|0.5802|-0.011|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4831|104.8335|-738.5306|0.2628|0.5855|-0.1467|0.7527|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.1017|104.7607|-736.0166|-0.2118|0.9761|-0.0365|0.0321|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.2382|104.9606|-735.9208|0.3832|0.9154|-0.0124|-0.1228|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.9324|105.0585|-738.962|0.3069|0.9381|0.116|-0.1108|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.4783|98.3897|-710.6971|-0.0263|0.7463|0.3526|0.5639|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.5662|98.1999|-709.3559|0.2512|0.9576|0.0689|-0.1229|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.8011|98.1577|-709.4333|-0.3055|0.9474|0.0365|0.0886|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.632|98.31|-710.0187|-0.2374|0.9517|0.1605|0.1103|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.0785|98.4051|-710.931|-0.2809|0.9485|0.0763|0.1254|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9638|98.3651|-708.7755|-0.2374|0.9517|0.1605|0.1103|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2317|98.2082|-709.1927|0.2302|0.9365|-0.1808|0.1933|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3251|98.4053|-708.5326|0.2679|0.9165|-0.0801|0.286|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2793|98.2093|-709.8037|0.2679|0.9165|-0.0801|0.286|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.9543|98.8008|-710.8433|0.0341|0.8049|0.5916|-0.0317|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3644|98.1242|-710.4938|0.2491|0.5932|-0.1033|0.7586|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9508|98.1159|-707.9587|-0.2534|0.9661|-0.0222|0.0436|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.0759|98.1503|-707.8858|0.3412|0.9321|-0.0016|-0.1213|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.7978|98.3992|-710.9119|0.2633|0.9495|0.127|-0.1136|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.6678|101.4899|-738.7498|0.016|0.7562|0.3083|0.577|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.767|101.4454|-737.3884|0.3117|0.9399|0.0621|-0.1244|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.9857|101.2502|-737.4872|-0.2474|0.9655|0.0222|0.0778|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.8244|101.408|-738.0723|-0.1782|0.9674|0.1438|0.1079|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.2681|101.5488|-738.977|-0.2228|0.9659|0.0593|0.1174|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.186|101.4512|-736.8369|-0.1782|0.9674|0.1438|0.1079|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4395|101.4986|-737.2196|0.2831|0.9201|-0.2061|0.1757|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5698|101.6983|-736.5666|0.3193|0.9|-0.1115|0.2751|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4743|101.4794|-737.8312|0.3193|0.9|-0.1115|0.2751|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.1951|101.9587|-738.8975|0.0895|0.8082|0.582|-0.0025|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5342|101.3682|-738.5202|0.2746|0.5826|-0.1594|0.7482|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.1594|101.2249|-736.0139|-0.1942|0.9799|-0.0344|0.0298|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3046|101.4912|-735.9091|0.3993|0.9081|-0.009|-0.1258|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9893|101.5779|-738.9529|0.3237|0.932|0.1194|-0.1114|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.5278|96.644|-710.764|-0.0223|0.7544|0.3304|0.5667|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.6194|96.5306|-709.4117|0.2695|0.9539|0.0538|-0.1206|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.8517|96.4448|-709.496|-0.291|0.9531|0.0199|0.0808|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.6835|96.5823|-710.0842|-0.2228|0.9585|0.1431|0.1057|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.127|96.6648|-710.9959|-0.2668|0.9546|0.0589|0.1188|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0259|96.6686|-708.8456|-0.2228|0.9585|0.1431|0.1057|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.2865|96.5557|-709.2468|0.2418|0.9299|-0.2007|0.191|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3912|96.7719|-708.5944|0.2779|0.9114|-0.1014|0.2861|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3298|96.5344|-709.8578|0.2779|0.9114|-0.1014|0.2861|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.0167|97.0672|-710.9211|0.05|0.8141|0.5781|-0.0238|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.407|96.4221|-710.5453|0.2456|0.5896|-0.1269|0.7589|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0104|96.4482|-708.0216|-0.238|0.9698|-0.0386|0.0358|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.1382|96.5476|-707.9378|0.3587|0.9257|-0.0166|-0.1185|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.8464|96.669|-710.9749|0.2814|0.9467|0.1118|-0.1101|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.4725|95.0427|-710.8865|-0.0581|0.7664|0.3108|0.5591|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5679|95.0029|-709.5275|0.2566|0.96|0.014|-0.1112|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.8025|94.9552|-709.6064|-0.3111|0.9477|-0.016|0.0686|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.6299|95.0402|-710.2043|-0.244|0.9592|0.1074|0.094|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.0715|95.0308|-711.1185|-0.2885|0.9512|0.0236|0.1068|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.968|95.2357|-708.977|-0.244|0.9592|0.1074|0.094|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2342|95.0287|-709.3644|0.2172|0.9256|-0.2336|0.2037|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3304|95.2991|-708.7313|0.2499|0.9117|-0.132|0.2983|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2786|94.9612|-709.972|0.2499|0.9117|-0.132|0.2983|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9465|95.4335|-711.0752|0.0364|0.8369|0.5451|-0.0326|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3605|94.7991|-710.6486|0.2049|0.5888|-0.1362|0.77|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.96|95.08|-708.1373|-0.2568|0.9631|-0.0759|0.0268|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.0853|95.1179|-708.0585|0.3463|0.9307|-0.0552|-0.1044|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.7909|95.0264|-711.0974|0.2683|0.9552|0.0724|-0.1013|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|WeaponRack_LOD2|2840|StickHeld_Stippling|639.976|92.993|-713.775|0.028|0|-0.012|0.9995|1|1|1|13|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.6675|98.3617|-737.4061|0.2828|0.9499|0.0551|-0.1215|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.336|98.3959|-737.2401|0.2544|0.9268|-0.2037|0.1866|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.4489|98.609|-736.588|0.2905|0.9079|-0.1057|0.283|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3765|98.3737|-737.8512|0.2905|0.9079|-0.1057|0.283|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.1921|98.3916|-735.9305|0.3716|0.9204|-0.0155|-0.1204|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.4677|96.2734|-724.8309|-0.0493|0.7609|0.323|0.5606|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.5609|96.1902|-723.4754|0.2549|0.9597|0.0296|-0.1145|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.7957|96.1449|-723.5538|-0.3099|0.9478|-0.0011|0.0743|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.624|96.249|-724.1489|-0.2425|0.9573|0.1225|0.0986|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.067|96.2689|-725.0638|-0.2868|0.9506|0.0386|0.1121|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.9601|96.4051|-722.9155|-0.2425|0.9573|0.1225|0.0986|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.2269|96.2108|-723.3121|0.2206|0.9291|-0.2186|0.2009|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3222|96.4608|-722.6704|0.2548|0.9134|-0.1172|0.295|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.2723|96.1628|-723.9214|0.2548|0.9134|-0.1172|0.295|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.942|96.67|-725.0079|0.0354|0.8281|0.5585|-0.0325|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3552|96.0224|-724.6027|0.2173|0.5902|-0.1266|0.767|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.9508|96.2226|-722.0812|-0.2562|0.9642|-0.0607|0.0316|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.076|96.2582|-722.0042|0.3446|0.9315|-0.04|-0.1091|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.7863|96.2639|-725.0433|0.2667|0.954|0.0879|-0.1048|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|DryingRack_LOD2|1402|StickHeld_Stippling|622.1224|96.4741|-719.4285|0.1269|0|-0.082|0.9885|1|1|1|13|0|ForestOverlay_Building
```

In replay-base.txt:

```
mesh|polySurface1|1083|StickHeld|628.6265|97.9979|-724.7787|-0.0001|0.7591|0.3081|0.5735|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.7253|97.9576|-723.4175|0.3006|0.9446|0.051|-0.1215|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.9488|97.7925|-723.5112|-0.2609|0.9623|0.0131|0.0755|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.7842|97.934|-724.0995|-0.1921|0.9664|0.1352|0.1047|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.2258|98.0416|-725.0074|-0.2367|0.9634|0.0508|0.1148|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.1428|98.012|-722.865|-0.1921|0.9664|0.1352|0.1047|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3962|98.0056|-723.2501|0.2693|0.9214|-0.213|0.1818|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5204|98.2219|-722.6012|0.3047|0.9027|-0.1169|0.2803|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4324|97.9748|-723.8611|0.3047|0.9027|-0.1169|0.2803|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.1418|98.451|-724.9363|0.0786|0.8153|0.5737|-0.0088|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4962|97.8511|-724.5477|0.2593|0.5841|-0.1554|0.7533|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.121|97.802|-722.0375|-0.2074|0.9768|-0.0442|0.0289|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2598|98.0214|-721.9399|0.3886|0.9132|-0.0197|-0.121|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9462|98.0639|-724.9841|0.3125|0.9374|0.1086|-0.1091|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
```

In replay-floats.txt:

```
mesh|polySurface1|1083|StickHeld|692.6872|43.6467|-312.3712|-0.3494|0.4977|0.6995|-0.3755|1|4.2584|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|692.4641|43.0837|-313.312|0.0205|0.4318|0.9017|0.0109|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|692.7344|43.2825|-314.207|0.0033|0.0597|0.9536|-0.2951|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|691.8344|43.2843|-314.207|0.0008|-0.0023|0.9422|0.3349|1|1|1|28|0|ForestOverlay_Building
```

In replay-raft-hit.txt:

```
mesh|polySurface1|1083|StickHeld|716.9348|43.6465|-270.97|-0.143|0.3745|0.7685|-0.4987|1|4.2584|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.2471|43.0828|-271.6492|0.2683|0.4181|0.861|-0.1093|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.0012|43.2815|-272.5512|0.2664|-0.024|0.9154|-0.3007|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|715.2383|43.2822|-272.0737|0.2609|0.0903|0.9056|0.322|1|1|1|28|0|ForestOverlay_Building
```

In replay-raft-mended.txt:

```
mesh|polySurface1|1083|StickHeld|716.9348|43.6465|-270.9696|-0.143|0.3745|0.7685|-0.4987|1|4.2584|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.2471|43.0828|-271.6488|0.2683|0.4181|0.861|-0.1093|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.0012|43.2815|-272.5508|0.2664|-0.024|0.9154|-0.3007|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|715.2383|43.2822|-272.0733|0.2609|0.0903|0.9056|0.322|1|1|1|28|0|ForestOverlay_Building
```

In replay-rowed.txt:

```
mesh|polySurface1|1083|StickHeld|716.2471|43.0828|-271.6496|0.2683|0.4181|0.861|-0.1093|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.0012|43.2815|-272.5517|0.2664|-0.024|0.9154|-0.3007|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|715.2383|43.2822|-272.0741|0.2609|0.0903|0.9056|0.322|1|1|1|28|0|ForestOverlay_Building
```

In replay-trap-set.txt:

```
skinned|char_stick_geo_temp4|1082|StickHeld|636.0239|93.4436|-704.0229|0|0|0|1|0.553|1.2135|7.1237|21|0|ForestOverlay_Building
skinned|char_stick_geo_temp2|1081|StickHeld|635.8615|94.6152|-704.7654|0|0|0|1|0.7384|6.4491|1.0327|21|0|ForestOverlay_Building
```

In replay-trap-sprung.txt:

```
skinned|char_stick_geo_temp4|1082|StickHeld|636.3364|91.8477|-704.2705|0|0|0|1|1.3864|1.4292|7.1151|21|0|ForestOverlay_Building
skinned|char_stick_geo_temp2|1081|StickHeld|634.4059|94.263|-704.3391|0|0|0|1|2.8658|5.904|1.9128|21|0|ForestOverlay_Building
```

#### round38-20261226-040637

In run-among-hurt.txt, run-among-repaired.txt, run-among-whole.txt, run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickPickUp|617.6414|98.5097|-724.6816|-0.0158|-0.6039|-0.7855|-0.134|1|1|1|28|0|Sapling5_Cut(Clone)
mesh|polySurface1|1083|StickPickUp|617.9485|98.4352|-724.6602|-0.5338|-0.2984|-0.5633|-0.5556|1|1|1|28|0|Sapling5_Cut(Clone)
mesh|polySurface1|1083|StickHeld|614.595|100.7935|-724.7071|-0.0027|-0.7503|-0.3304|-0.5726|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
```

In run-among-hurt.txt:

```
mesh|polySurface1|1083|StickHeld|613.6859|100.6766|-723.355|-0.2876|-0.948|-0.0684|0.1178|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9133|100.5418|-723.4468|0.2783|-0.9553|-0.0423|-0.0906|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7495|100.7052|-724.0298|0.2087|-0.9567|-0.1647|-0.1189|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1949|100.8378|-724.9366|0.2521|-0.956|-0.0728|-0.1311|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.098|100.7387|-722.7905|0.208|-0.957|-0.1639|-0.1182|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.355|100.7097|-723.1892|-0.2552|-0.9314|0.1852|-0.1821|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4699|100.9018|-722.5302|-0.3005|-0.9053|0.0959|-0.2847|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3953|100.7058|-723.8007|-0.3004|-0.9051|0.096|-0.2851|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.101|101.2431|-724.8495|-0.0674|-0.7993|-0.5969|0.0129|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4662|100.6123|-724.4911|-0.2589|-0.5903|0.1349|-0.7526|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0754|100.493|-721.9736|0.2247|-0.9734|0.0242|-0.0372|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2091|100.6671|-721.8799|-0.3769|-0.918|-0.0054|0.1232|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.9149|100.8539|-724.9149|-0.2928|-0.94|-0.136|0.1104|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-among-repaired.txt, run-among-whole.txt, run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickHeld|613.6859|100.6766|-723.355|-0.287|-0.9471|-0.0707|0.1253|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9133|100.5418|-723.4468|0.27|-0.9586|-0.0329|-0.0846|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7495|100.7052|-724.0298|0.2009|-0.9608|-0.1558|-0.111|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1949|100.8378|-724.9366|0.245|-0.959|-0.0719|-0.1229|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.098|100.7387|-722.7905|0.2009|-0.9608|-0.1558|-0.111|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.355|100.7097|-723.1892|-0.2636|-0.928|0.1908|-0.1815|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4699|100.9018|-722.5302|-0.3012|-0.9073|0.0937|-0.2781|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3953|100.7058|-723.8007|-0.3012|-0.9073|0.0937|-0.2781|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.101|101.2431|-724.8495|-0.0673|-0.804|-0.5907|0.0135|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4662|100.6123|-724.4911|-0.2693|-0.5872|0.1336|-0.7515|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0754|100.493|-721.9736|0.2177|-0.975|0.0239|-0.0373|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2091|100.6671|-721.8799|-0.376|-0.918|0.0009|0.1258|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.9149|100.8539|-724.9149|-0.2993|-0.9387|-0.1278|0.1138|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-back.txt, run-stands.txt:

```
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

In run-base-one-less.txt, run-base.txt:

```
mesh|polySurface1|1083|StickHeld|641.6677|98.3625|-737.4059|-0.2825|-0.9499|-0.0551|0.1217|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3365|98.3962|-737.2408|-0.2544|-0.9268|0.204|-0.1865|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.4492|98.6101|-736.5882|-0.2906|-0.9079|0.1059|-0.283|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3765|98.374|-737.852|-0.2906|-0.9079|0.1059|-0.283|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.192|98.392|-735.9307|-0.3717|-0.9204|0.016|0.1204|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.6735|101.4849|-738.7448|-0.0174|-0.7562|-0.3074|-0.5774|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7729|101.4439|-737.3827|-0.313|-0.9395|-0.0624|0.1247|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9908|101.244|-737.4822|0.2459|-0.9659|-0.0216|-0.0781|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.8298|101.4031|-738.0671|0.1765|-0.9677|-0.1435|-0.1083|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.274|101.5449|-738.9717|0.2212|-0.9663|-0.0595|-0.1176|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1918|101.445|-736.832|0.1765|-0.9677|-0.1435|-0.1083|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4459|101.4976|-737.2147|-0.2846|-0.9196|0.2066|-0.1751|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5769|101.6974|-736.561|-0.321|-0.8995|0.112|-0.2746|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4799|101.4785|-737.8264|-0.321|-0.8995|0.112|-0.2746|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.2019|101.9563|-738.8926|-0.0909|-0.8082|-0.5819|0.0013|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5391|101.3668|-738.515|-0.2756|-0.5821|0.1605|-0.748|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1647|101.2182|-736.0098|0.193|-0.9802|0.0343|-0.0298|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3109|101.4903|-735.9036|-0.4009|-0.9074|0.0092|0.126|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9954|101.5758|-738.9479|-0.3252|-0.9315|-0.1191|0.1116|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.6151|104.9953|-738.7557|-0.0006|-0.756|-0.3163|-0.5731|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.7106|104.9275|-737.3972|-0.2952|-0.9457|-0.058|0.1229|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.9357|104.7737|-737.4904|0.2646|-0.9609|-0.0198|-0.0791|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.7714|104.9233|-738.0768|0.1955|-0.9644|-0.1424|-0.1072|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.2146|105.0387|-738.9847|0.2401|-0.9618|-0.0585|-0.1179|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.126|104.9859|-736.8405|0.1955|-0.9644|-0.1424|-0.1072|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.381|104.9696|-737.231|-0.2669|-0.9239|0.2052|-0.1818|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.5015|105.178|-736.5779|-0.3032|-0.9045|0.1086|-0.2795|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4185|104.9485|-737.8423|-0.3032|-0.9045|0.1086|-0.2795|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1266|105.4474|-738.9082|-0.0742|-0.8114|-0.5796|0.0103|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.485|104.8353|-738.5301|-0.2626|-0.5851|0.1473|-0.753|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.1038|104.7629|-736.0171|0.2116|-0.9761|0.037|-0.0321|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.2405|104.9646|-735.9204|-0.3839|-0.9151|0.0134|0.1227|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.935|105.0591|-738.9622|-0.3074|-0.9381|-0.1151|0.1109|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6188|105.8776|-738.7892|0.0009|-0.7587|-0.3093|-0.5733|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.7169|105.8341|-737.428|-0.2989|-0.9451|-0.0514|0.1217|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.9408|105.672|-737.5215|0.2623|-0.9619|-0.0131|-0.0763|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.7761|105.8143|-738.1097|0.1934|-0.966|-0.1355|-0.1052|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.2181|105.9201|-739.0179|0.2381|-0.963|-0.0517|-0.1154|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.1337|105.8922|-736.8751|0.1934|-0.966|-0.1355|-0.1052|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3879|105.8805|-737.2617|-0.2681|-0.9218|0.2125|-0.1821|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.5109|106.0973|-736.6119|-0.3038|-0.9031|0.116|-0.2804|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4239|105.8505|-737.8727|-0.3038|-0.9031|0.116|-0.2804|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.1325|106.3304|-738.947|-0.0772|-0.8153|-0.5739|0.009|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4883|105.7273|-738.559|-0.2589|-0.5841|0.1538|-0.7537|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.112|105.6808|-736.0486|0.2091|-0.9765|0.0437|-0.0295|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2501|105.8946|-735.9509|-0.3873|-0.9138|0.0198|0.121|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.9386|105.9425|-738.9952|-0.311|-0.9379|-0.1085|0.1094|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.4675|96.2731|-724.8322|0.0497|-0.7609|-0.3232|-0.5605|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.5604|96.1901|-723.4763|-0.2542|-0.9599|-0.0296|0.1147|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.7952|96.1452|-723.5557|0.3104|-0.9476|0.0016|-0.0748|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.6234|96.2497|-724.1498|0.2428|-0.9572|-0.1222|-0.099|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.0669|96.268|-725.0649|0.2872|-0.9505|-0.0389|-0.1124|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.9592|96.4061|-722.9165|0.2428|-0.9572|-0.1222|-0.099|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.2268|96.2099|-723.314|-0.2202|-0.9291|0.2188|-0.201|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3215|96.4607|-722.6717|-0.2546|-0.9135|0.1172|-0.295|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.2717|96.1618|-723.9233|-0.2546|-0.9135|0.1172|-0.295|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.941|96.6702|-725.0096|-0.035|-0.8283|-0.5582|0.0322|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.3547|96.0212|-724.6041|-0.217|-0.5901|0.1262|-0.7673|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|642.9498|96.2233|-722.083|0.2569|-0.964|0.0607|-0.0319|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.075|96.2572|-722.0055|-0.3444|-0.9316|0.0406|0.109|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|641.7864|96.2637|-725.0449|-0.2662|-0.9542|-0.0873|0.105|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.535|102.948|-724.6597|0.0058|-0.7436|-0.3513|-0.5689|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.6212|102.7605|-723.3187|-0.2666|-0.952|-0.0817|0.1266|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.8536|102.676|-723.4036|0.2876|-0.9523|-0.0459|-0.0912|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6878|102.848|-723.9836|0.2187|-0.9541|-0.1697|-0.1143|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.1352|102.9827|-724.8913|0.2624|-0.9525|-0.0858|-0.1284|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.0256|102.8627|-722.741|0.2187|-0.9541|-0.1697|-0.1143|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2881|102.7764|-723.1549|-0.2485|-0.9346|0.1741|-0.1854|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3905|102.9554|-722.4902|-0.2874|-0.913|0.0752|-0.2795|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.333|102.79|-723.7659|-0.2874|-0.913|0.0752|-0.2795|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.0249|103.3816|-724.7945|-0.0491|-0.7974|-0.601|0.0227|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.4126|102.7174|-724.4578|-0.268|-0.5911|0.1102|-0.7528|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|601.0065|102.595|-721.9309|0.236|-0.9707|0.0113|-0.0445|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.1343|102.6938|-721.8484|-0.3564|-0.9256|-0.0101|0.127|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.8547|102.9873|-724.8715|-0.2789|-0.9431|-0.1389|0.1165|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.473|95.0417|-710.8863|0.058|-0.7665|-0.3106|-0.5592|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5681|95.0038|-709.5269|-0.2566|-0.96|-0.0139|0.1113|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.8027|94.9549|-709.6069|0.3111|-0.9477|0.0167|-0.0689|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.63|95.0403|-710.2039|0.2437|-0.9593|-0.1069|-0.0943|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.0719|95.0296|-711.1181|0.2883|-0.9512|-0.0237|-0.107|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.968|95.2362|-708.9768|0.2437|-0.9593|-0.1069|-0.0943|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2347|95.0293|-709.3647|-0.2173|-0.9255|0.2342|-0.2036|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3308|95.3007|-708.7311|-0.2502|-0.9116|0.1324|-0.2982|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2786|94.9615|-709.9722|-0.2502|-0.9116|0.1324|-0.2982|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9466|95.4335|-711.0756|-0.0365|-0.8372|-0.5447|0.032|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3603|94.7987|-710.6484|-0.2048|-0.5885|0.1364|-0.7702|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9599|95.0805|-708.1378|0.2569|-0.9631|0.0761|-0.0269|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.0853|95.1192|-708.0582|-0.3466|-0.9305|0.0559|0.1042|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7914|95.0262|-711.0974|-0.2685|-0.9552|-0.0717|0.1015|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.5263|96.6449|-710.7671|0.0224|-0.7541|-0.331|-0.5667|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.6175|96.5305|-709.4146|-0.2688|-0.9541|-0.0542|0.1208|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.8499|96.4449|-709.4989|0.2914|-0.9529|-0.0197|-0.0814|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.6816|96.5835|-710.087|0.223|-0.9584|-0.1433|-0.1063|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.1256|96.6653|-710.9989|0.2671|-0.9544|-0.0596|-0.1192|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.0235|96.6691|-708.8484|0.223|-0.9584|-0.1433|-0.1063|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.285|96.5546|-709.2507|-0.2415|-0.93|0.2005|-0.191|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.389|96.7711|-708.5975|-0.2779|-0.9115|0.101|-0.286|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.3278|96.5339|-709.8617|-0.2779|-0.9115|0.101|-0.286|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|614.0144|97.0687|-710.9243|-0.0496|-0.814|-0.5782|0.0235|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.4053|96.4228|-710.5487|-0.2457|-0.5894|0.1262|-0.7592|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|615.008|96.4474|-708.0245|0.2386|-0.9697|0.0382|-0.0362|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.1357|96.5453|-707.9412|-0.3585|-0.9258|0.0167|0.1185|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|613.8451|96.6702|-710.9784|-0.2809|-0.9468|-0.1116|0.1104|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.4785|98.3903|-710.6996|0.0264|-0.7464|-0.3524|-0.564|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.566|98.2021|-709.3579|-0.251|-0.9577|-0.0687|0.123|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.801|98.1593|-709.4365|0.3055|-0.9474|-0.0357|-0.0889|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.6318|98.3117|-710.0209|0.2372|-0.9518|-0.16|-0.1106|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.0787|98.4053|-710.9335|0.2808|-0.9484|-0.0763|-0.1256|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.9634|98.3675|-708.7778|0.2372|-0.9518|-0.16|-0.1106|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2319|98.2101|-709.1957|-0.2301|-0.9364|0.1813|-0.1932|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.3251|98.4082|-708.535|-0.268|-0.9165|0.0805|-0.2859|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.2789|98.2109|-709.8067|-0.268|-0.9165|0.0805|-0.2859|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.954|98.8023|-710.8465|-0.0341|-0.8052|-0.5912|0.0312|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.364|98.125|-710.4964|-0.2489|-0.5929|0.1034|-0.7588|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|600.9504|98.1184|-707.9617|0.2536|-0.9661|0.0224|-0.0438|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.0754|98.1529|-707.8881|-0.3414|-0.9321|0.0024|0.1212|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|599.7981|98.4005|-710.9147|-0.2633|-0.9496|-0.1262|0.1138|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
mesh|DryingRack_LOD2|1402|StickHeld_Stippling|622.1228|96.4751|-719.4286|0.1266|0|-0.0822|0.9885|1|1|1|13|0|DryingRackLiteBuilt(Clone)
mesh|WeaponRack_LOD2|2840|StickHeld_Stippling|639.9755|92.9933|-713.7755|0.0279|0|-0.0123|0.9995|1|1|1|13|0|WeaponRackBuilt(Clone)
```

In run-base.txt:

```
mesh|polySurface1|1083|StickHeld|628.6266|97.997|-724.78|0.0003|-0.7591|-0.308|-0.5735|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.7251|97.958|-723.4183|-0.3002|-0.9447|-0.0508|0.1216|1.3259|1.7152|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.9486|97.7925|-723.5121|0.2611|-0.9622|-0.0124|-0.0758|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.7841|97.9343|-724.1005|0.1921|-0.9664|-0.1347|-0.105|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.2258|98.0402|-725.0086|0.2369|-0.9634|-0.0509|-0.1151|1.3259|0.8222|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1424|98.0131|-722.8661|0.1921|-0.9664|-0.1347|-0.105|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.3964|98.0055|-723.2519|-0.2691|-0.9214|0.2135|-0.1818|1.3259|1.8291|1.3259|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.5202|98.2229|-722.6025|-0.3047|-0.9027|0.1172|-0.2803|1.5|1.811|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4319|97.9745|-723.8629|-0.3047|-0.9027|0.1172|-0.2803|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|628.1414|98.4509|-724.9383|-0.0784|-0.8156|-0.5732|0.0084|1.5|3.3926|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.4957|97.85|-724.5491|-0.259|-0.5838|0.1553|-0.7536|1.5|1.4193|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|629.1205|97.8031|-722.0393|0.2078|-0.9767|0.0444|-0.029|1.5|2.0692|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.2592|98.022|-721.9411|-0.3886|-0.9132|0.0204|0.1209|1.5|1.9404|1.5|0|0|LeafHutBuilt(Clone)
mesh|polySurface1|1083|StickHeld|627.9464|98.0634|-724.9857|-0.3123|-0.9375|-0.1078|0.1093|1.3259|0.771|1.3259|0|0|LeafHutBuilt(Clone)
```

In run-floats.txt:

```
mesh|polySurface1|1083|StickHeld|692.6864|43.6466|-312.3712|-0.35|0.4972|0.6997|-0.3751|1|4.2584|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|692.4634|43.0836|-313.3117|0.0205|0.432|0.9016|0.0109|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|692.7338|43.2826|-314.2067|0.0038|0.0597|0.9536|-0.2951|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|691.8338|43.284|-314.2067|0.0008|-0.0023|0.9424|0.3345|1|1|1|28|0|RaftBuilt(Clone)
```

In run-gone-again.txt, run-gone.txt:

```
mesh||4|BillBoardFlareGunSheen|640.1901|91.8269|-714.0552|0.5057|-0.0859|0.8498|0.1214|0.9996|0.9996|0.9996|28|0|FlareGunEmpty(Clone)
mesh|default|4380|flareGunPickUp|640.5139|92.9908|-713.9826|0.0159|0.0184|-0.7143|0.6994|1.13|1.13|1.13|28|0|FlareGunEmpty(Clone)
```

In run-raft-hit.txt, run-raft-mended.txt:

```
mesh|polySurface1|1083|StickHeld|716.9385|43.6465|-270.9691|-0.1435|0.3746|0.7691|-0.4977|1|4.2584|1|28|0|RaftBuilt(Clone)
```

In run-raft-hit.txt, run-raft-mended.txt, run-rowed.txt:

```
mesh|polySurface1|1083|StickHeld|716.251|43.0836|-271.6484|0.2682|0.4183|0.861|-0.1086|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|716.0059|43.2826|-272.5507|0.2666|-0.0239|0.9156|-0.3001|1|1|1|28|0|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|715.2427|43.284|-272.0736|0.2606|0.09|0.9056|0.3222|1|1|1|28|0|RaftBuilt(Clone)
```

In run-rowed.txt:

```
mesh|default|1481|StickHeld|715.4467|45.7126|-271.4197|0.8257|-0.3123|0.4198|-0.2109|1|1|1|0|1|RaftBuilt(Clone)
mesh|polySurface1|1083|StickHeld|717.945|41.6918|-272.27|-0.2725|0.1611|-0.0343|-0.948|1|4.2584|1|28|0|RaftBuilt(Clone)
```

In replay-back.txt, replay-stands.txt:

```
mesh|default|376|StickHeld|640.0753|93.8611|-713.1644|-0.1132|0.0154|0.1056|0.9878|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0045|94.1833|-713.8956|0.2998|-0.0033|-0.0115|0.9539|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|639.8844|93.9867|-712.8761|-0.1968|-0.1341|-0.1294|0.9626|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0108|94.4485|-713.9108|0.0198|0.0197|-0.7132|0.7004|2|2.5544|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|639.9911|93.6447|-714.5057|0.3598|0.3574|0.6227|-0.5959|2|2.2649|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|641.8595|94.2941|-714.2017|-0.1083|0.881|0.3|-0.3495|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|638.0079|94.3333|-713.2505|-0.2315|-0.5162|0.1349|0.8135|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|640.0323|95.3386|-713.6436|0.1754|0.1761|-0.6826|0.6872|2|2.4477|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|638.1935|94.382|-714.1992|0.299|0.3585|0.1116|0.8773|2|2|2|21|0|ForestOverlay_Building
mesh|default|376|StickHeld|641.9968|94.2354|-713.2133|-0.2681|0.0035|-0.0115|0.9633|2|2|2|21|0|ForestOverlay_Building
```

In replay-base-one-less.txt, replay-base.txt:

```
mesh|polySurface1|1083|StickHeld|613.9157|100.8535|-724.9151|0.2998|0.9385|0.1281|-0.1136|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.21|100.6688|-721.8803|0.3763|0.9179|-0.0005|-0.1259|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0762|100.4931|-721.9736|-0.217|0.9752|-0.0241|0.037|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4664|100.6124|-724.4915|0.2694|0.5874|-0.1342|0.7513|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1017|101.2426|-724.8497|0.0677|0.8039|0.5908|-0.0138|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3958|100.7067|-723.8005|0.3013|0.9072|-0.0939|0.2781|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4705|100.9024|-722.5308|0.3013|0.9072|-0.0939|0.2781|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3551|100.7109|-723.189|0.2639|0.9279|-0.1908|0.1815|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0988|100.7382|-722.7914|-0.2006|0.9608|0.1559|0.1106|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1947|100.8375|-724.9376|-0.2447|0.9592|0.0715|0.1225|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.7498|100.7046|-724.0307|-0.2006|0.9608|0.1559|0.1106|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.9135|100.542|-723.4476|-0.2695|0.9587|0.0333|0.0841|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.6862|100.677|-723.3559|0.2877|0.9469|0.0705|-0.1251|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.595|100.7936|-724.7077|0.0028|0.7505|0.33|0.5726|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.5342|102.948|-724.6596|-0.0059|0.7438|0.3508|0.5689|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.6208|102.7609|-723.319|0.2671|0.9519|0.0813|-0.1264|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.8531|102.6767|-723.4037|-0.2874|0.9524|0.0461|0.0907|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.6874|102.8477|-723.9838|-0.2187|0.9542|0.1696|0.1138|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.1353|102.9819|-724.8917|-0.2623|0.9527|0.0852|0.128|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.0256|102.8631|-722.7411|-0.2187|0.9542|0.1696|0.1138|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2884|102.7774|-723.1541|0.2486|0.9346|-0.1742|0.1855|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3902|102.9564|-722.4902|0.2872|0.913|-0.0755|0.2796|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3328|102.7906|-723.7651|0.2872|0.913|-0.0755|0.2796|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.0247|103.381|-724.7953|0.0494|0.7975|0.6009|-0.0231|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4122|102.717|-724.4576|0.2679|0.5913|-0.1107|0.7526|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.0067|102.5966|-721.931|-0.2356|0.9708|-0.0117|0.0441|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.1344|102.696|-721.8481|0.3565|0.9256|0.0103|-0.127|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.8547|102.9865|-724.8712|0.2792|0.943|0.1391|-0.1162|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.6189|105.8778|-738.7897|-0.0008|0.759|0.3086|0.5733|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.7175|105.8357|-737.4287|0.2996|0.9449|0.0509|-0.1214|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9413|105.6731|-737.5222|-0.2618|0.9621|0.0132|0.0756|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.7766|105.8142|-738.1105|-0.1931|0.9662|0.1353|0.1047|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.218|105.9198|-739.0188|-0.2377|0.9632|0.0509|0.1149|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.1348|105.8929|-736.8759|-0.1931|0.9662|0.1353|0.1047|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3882|105.883|-737.2614|0.2684|0.9217|-0.2128|0.1821|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.5118|106.0996|-736.6124|0.3038|0.903|-0.1165|0.2805|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4246|105.8524|-737.8724|0.3038|0.903|-0.1165|0.2805|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.1334|106.3299|-738.9474|0.0777|0.8153|0.5737|-0.0092|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.4886|105.7278|-738.5592|0.2588|0.5842|-0.1546|0.7535|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|601.1132|105.6831|-736.0493|-0.2083|0.9766|-0.0442|0.029|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2515|105.8986|-735.9512|0.3877|0.9136|-0.0198|-0.1209|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.9385|105.9424|-738.9953|0.3116|0.9377|0.1085|-0.1091|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.6152|104.9946|-738.7565|0.0007|0.7562|0.3156|0.5732|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.7112|104.9281|-737.3981|0.296|0.9455|0.0575|-0.1227|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.9362|104.7739|-737.4913|-0.264|0.9611|0.0199|0.0784|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.7719|104.9223|-738.0779|-0.1953|0.9645|0.1422|0.1067|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.2147|105.0384|-738.9855|-0.2397|0.962|0.0578|0.1174|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.1271|104.9857|-736.8416|-0.1953|0.9645|0.1422|0.1067|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3814|104.9712|-737.2309|0.2673|0.9237|-0.2055|0.1818|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.5024|105.1794|-736.5787|0.3033|0.9044|-0.1091|0.2796|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4193|104.9494|-737.8422|0.3033|0.9044|-0.1091|0.2796|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.1275|105.4461|-738.9089|0.0747|0.8115|0.5794|-0.0106|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4855|104.8359|-738.5303|0.2626|0.5853|-0.1481|0.7527|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.1049|104.7639|-736.0172|-0.2109|0.9763|-0.0375|0.0316|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.2418|104.9676|-735.9209|0.3842|0.915|-0.0133|-0.1226|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.9349|105.0582|-738.9626|0.308|0.9379|0.1151|-0.1106|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.4783|98.3907|-710.6991|-0.0263|0.7463|0.3526|0.5639|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.5662|98.2009|-709.3579|0.2512|0.9576|0.0689|-0.1229|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.8011|98.1587|-709.4354|-0.3055|0.9474|0.0365|0.0886|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.632|98.311|-710.0207|-0.2374|0.9517|0.1605|0.1103|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.0785|98.4061|-710.933|-0.2809|0.9485|0.0763|0.1254|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9638|98.3661|-708.7775|-0.2374|0.9517|0.1605|0.1103|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2317|98.2092|-709.1947|0.2302|0.9365|-0.1808|0.1933|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3251|98.4063|-708.5346|0.2679|0.9165|-0.0801|0.286|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.2793|98.2103|-709.8057|0.2679|0.9165|-0.0801|0.286|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.9543|98.8018|-710.8453|0.0341|0.8049|0.5916|-0.0317|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.3644|98.1252|-710.4958|0.2491|0.5932|-0.1033|0.7586|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|600.9508|98.1169|-707.9607|-0.2534|0.9661|-0.0222|0.0436|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.0759|98.1513|-707.8878|0.3412|0.9321|-0.0016|-0.1213|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|599.7988|98.4001|-710.9139|0.2633|0.9495|0.127|-0.1136|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.673|101.4851|-738.7448|0.0175|0.7563|0.3071|0.5774|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.7728|101.4441|-737.3829|0.3136|0.9393|0.0622|-0.1245|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.9905|101.2442|-737.4824|-0.2455|0.966|0.0221|0.0776|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.8296|101.4026|-738.0673|-0.1763|0.9678|0.1437|0.1079|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.2734|101.5456|-738.9717|-0.2209|0.9664|0.0592|0.1172|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.192|101.4444|-736.8322|-0.1763|0.9678|0.1437|0.1079|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4455|101.4986|-737.2139|0.2849|0.9195|-0.2065|0.1751|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.577|101.6978|-736.561|0.3211|0.8994|-0.1121|0.2746|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4799|101.4793|-737.8255|0.3211|0.8994|-0.1121|0.2746|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.2021|101.9558|-738.8922|0.0913|0.8081|0.582|-0.0015|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.539|101.3678|-738.5146|0.2757|0.5823|-0.161|0.7477|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.1649|101.2182|-736.009|-0.1923|0.9803|-0.0345|0.0295|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3113|101.4917|-735.9034|0.4011|0.9073|-0.0088|-0.126|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9947|101.5758|-738.9475|0.3256|0.9313|0.1196|-0.1114|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.5258|96.645|-710.767|-0.0223|0.7544|0.3304|0.5667|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.6174|96.5316|-709.4147|0.2695|0.9539|0.0538|-0.1206|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.8497|96.4458|-709.499|-0.291|0.9531|0.0199|0.0808|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.6816|96.5843|-710.0869|-0.2228|0.9585|0.1431|0.1057|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.125|96.6658|-710.9989|-0.2668|0.9546|0.0589|0.1188|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0239|96.6696|-708.8486|-0.2228|0.9585|0.1431|0.1057|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.2845|96.5567|-709.2498|0.2418|0.9299|-0.2007|0.191|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3892|96.7729|-708.5974|0.2779|0.9114|-0.1014|0.2861|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.3278|96.5354|-709.8608|0.2779|0.9114|-0.1014|0.2861|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|614.0146|97.0682|-710.9241|0.05|0.8141|0.5781|-0.0238|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.4051|96.424|-710.548|0.2456|0.5896|-0.1269|0.7589|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|615.0084|96.449|-708.0236|-0.238|0.9698|-0.0386|0.0358|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.1362|96.5486|-707.9408|0.3587|0.9257|-0.0166|-0.1185|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|613.8444|96.67|-710.9779|0.2814|0.9467|0.1118|-0.1101|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.4725|95.0427|-710.8865|-0.0581|0.7664|0.3108|0.5591|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5679|95.0029|-709.5275|0.2566|0.96|0.014|-0.1112|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.8025|94.9552|-709.6064|-0.3111|0.9477|-0.016|0.0686|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.6299|95.0402|-710.2043|-0.244|0.9592|0.1074|0.094|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.0724|95.0307|-711.1185|-0.2885|0.9512|0.0236|0.1068|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.968|95.2357|-708.977|-0.244|0.9592|0.1074|0.094|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2342|95.0287|-709.3644|0.2172|0.9256|-0.2336|0.2037|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3304|95.2991|-708.7313|0.2499|0.9117|-0.132|0.2983|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2786|94.9612|-709.972|0.2499|0.9117|-0.132|0.2983|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9465|95.4335|-711.0752|0.0364|0.8369|0.5451|-0.0326|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3605|94.7991|-710.6486|0.2049|0.5888|-0.1362|0.77|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.96|95.08|-708.1373|-0.2568|0.9631|-0.0759|0.0268|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.0853|95.1179|-708.0585|0.3463|0.9307|-0.0552|-0.1044|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.7909|95.0264|-711.0974|0.2683|0.9552|0.0724|-0.1013|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.6675|98.3617|-737.4061|0.2828|0.9499|0.0551|-0.1215|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.336|98.3959|-737.2401|0.2544|0.9268|-0.2037|0.1866|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.4489|98.609|-736.588|0.2905|0.9079|-0.1057|0.283|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3765|98.3737|-737.8512|0.2905|0.9079|-0.1057|0.283|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.1921|98.3916|-735.9305|0.3716|0.9204|-0.0155|-0.1204|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.4677|96.2734|-724.832|-0.0493|0.7609|0.323|0.5606|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.5609|96.1902|-723.4764|0.2549|0.9597|0.0296|-0.1145|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.7957|96.1449|-723.5549|-0.3099|0.9478|-0.0011|0.0743|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.624|96.249|-724.15|-0.2425|0.9573|0.1225|0.0986|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.067|96.2689|-725.0649|-0.2868|0.9506|0.0386|0.1121|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.9601|96.4051|-722.9165|-0.2425|0.9573|0.1225|0.0986|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.2269|96.2108|-723.3131|0.2206|0.9291|-0.2186|0.2009|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3222|96.4608|-722.6714|0.2548|0.9134|-0.1172|0.295|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.2723|96.1628|-723.9224|0.2548|0.9134|-0.1172|0.295|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.942|96.67|-725.0089|0.0354|0.8281|0.5585|-0.0325|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.3552|96.0224|-724.6037|0.2173|0.5902|-0.1266|0.767|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|642.9508|96.2226|-722.0822|-0.2562|0.9642|-0.0607|0.0316|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.076|96.2582|-722.0052|0.3446|0.9315|-0.04|-0.1091|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|641.7863|96.2639|-725.0443|0.2667|0.954|0.0879|-0.1048|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
mesh|WeaponRack_LOD2|2840|StickHeld_Stippling|639.976|92.993|-713.775|0.028|0|-0.012|0.9995|1|1|1|13|0|ForestOverlay_Building
mesh|DryingRack_LOD2|1402|StickHeld_Stippling|622.1224|96.4741|-719.4285|0.1269|0|-0.082|0.9885|1|1|1|13|0|ForestOverlay_Building
```

In replay-base.txt:

```
mesh|polySurface1|1083|StickHeld|628.6265|97.9979|-724.7797|-0.0001|0.7591|0.3081|0.5735|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.7253|97.9576|-723.4185|0.3006|0.9446|0.051|-0.1215|1.3259|1.7152|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.9488|97.7925|-723.5123|-0.2609|0.9623|0.0131|0.0755|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.7842|97.934|-724.1006|-0.1921|0.9664|0.1352|0.1047|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.2267|98.0414|-725.0085|-0.2367|0.9634|0.0508|0.1148|1.3259|0.8222|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.1428|98.012|-722.866|-0.1921|0.9664|0.1352|0.1047|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.3962|98.0056|-723.2512|0.2693|0.9214|-0.213|0.1818|1.3259|1.8291|1.3259|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.5204|98.2219|-722.6022|0.3047|0.9027|-0.1169|0.2803|1.5|1.811|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4324|97.9748|-723.8622|0.3047|0.9027|-0.1169|0.2803|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|628.1418|98.451|-724.9374|0.0786|0.8153|0.5737|-0.0088|1.5|3.3926|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.4962|97.8511|-724.5488|0.2593|0.5841|-0.1554|0.7533|1.5|1.4193|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|629.121|97.802|-722.0385|-0.2074|0.9768|-0.0442|0.0289|1.5|2.0692|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.2598|98.0214|-721.9409|0.3886|0.9132|-0.0197|-0.121|1.5|1.9404|1.5|0|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|627.9472|98.0637|-724.9852|0.3125|0.9374|0.1086|-0.1091|1.3259|0.771|1.3259|0|0|ForestOverlay_Building
```

In replay-floats.txt:

```
mesh|polySurface1|1083|StickHeld|692.6866|43.6437|-312.3722|-0.3493|0.498|0.6993|-0.3756|1|4.2584|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|692.4635|43.0799|-313.3124|0.0205|0.4322|0.9015|0.0109|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|692.7339|43.2779|-314.2077|0.0035|0.0601|0.9536|-0.2951|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|691.8339|43.2797|-314.2077|0.0007|-0.0019|0.9422|0.3349|1|1|1|28|0|ForestOverlay_Building
```

In replay-raft-hit.txt, replay-raft-mended.txt:

```
mesh|polySurface1|1083|StickHeld|716.9348|43.6465|-270.9696|-0.143|0.3745|0.7685|-0.4987|1|4.2584|1|28|0|ForestOverlay_Building
```

In replay-raft-hit.txt, replay-raft-mended.txt, replay-rowed.txt:

```
mesh|polySurface1|1083|StickHeld|716.2471|43.0828|-271.6487|0.2683|0.4181|0.861|-0.1093|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|716.0012|43.2815|-272.5508|0.2664|-0.024|0.9154|-0.3007|1|1|1|28|0|ForestOverlay_Building
mesh|polySurface1|1083|StickHeld|715.2383|43.2822|-272.0732|0.2609|0.0903|0.9056|0.322|1|1|1|28|0|ForestOverlay_Building
```

## 2. The flare gun and the weapon rack

### round38-20261226-030850

| file | `FlareGun` (fallen, `FlareGunEmpty(Clone)`) | `flareGunHeld` (on the rack) | lines of `WeaponRackBuilt(Clone)` |
|---|---|---|---|
| run-stands.txt | - | 56 | 66 |
| run-gone.txt | 2 | - | - |
| run-back.txt | - | 4 | 14 |
| run-gone-again.txt | 2 | - | - |
| replay-stands.txt | - | 56 | - |
| replay-gone.txt | - | - | - |
| replay-back.txt | - | 4 | - |
| replay-gone-again.txt | - | - | - |

### round38-20261226-040637

| file | `FlareGun` (fallen, `FlareGunEmpty(Clone)`) | `flareGunHeld` (on the rack) | lines of `WeaponRackBuilt(Clone)` |
|---|---|---|---|
| run-stands.txt | - | 24 | 34 |
| run-gone.txt | 2 | - | - |
| run-back.txt | - | 4 | 14 |
| run-gone-again.txt | 2 | - | - |
| replay-stands.txt | - | 24 | - |
| replay-gone.txt | - | - | - |
| replay-back.txt | - | 4 | - |
| replay-gone-again.txt | - | - | - |

So the fallen gun is not in run-stands.txt or run-back.txt; there the gun is on the rack. The replay's lines name their parent otherwise, hence no `WeaponRackBuilt` in them.

The rack's lines (each different one once, xN: times in that file):

round38-20261226-030850, run-stands.txt:

```
mesh|trigger|172|flareGunHeld|639.4922|94.5816|-713.9479|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x14
mesh|hammer|567|flareGunHeld|639.5447|94.5612|-713.8934|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x14
mesh|char_flaregun1|2012|flareGunHeld|639.5426|94.5879|-713.9624|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x14
mesh|barrel|1062|flareGunHeld|639.3199|94.6012|-714.0049|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x14
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

round38-20261226-030850, run-back.txt:

```
mesh|trigger|172|flareGunHeld|639.4922|94.5816|-713.9479|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|hammer|567|flareGunHeld|639.5447|94.5612|-713.8934|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|char_flaregun1|2012|flareGunHeld|639.5426|94.5879|-713.9624|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|barrel|1062|flareGunHeld|639.3199|94.6012|-714.0049|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

round38-20261226-040637, run-stands.txt:

```
mesh|trigger|172|flareGunHeld|639.4922|94.5816|-713.9479|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x6
mesh|hammer|567|flareGunHeld|639.5447|94.5612|-713.8934|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x6
mesh|char_flaregun1|2012|flareGunHeld|639.5426|94.5879|-713.9624|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x6
mesh|barrel|1062|flareGunHeld|639.3199|94.6012|-714.0049|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)   x6
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

round38-20261226-040637, run-back.txt:

```
mesh|trigger|172|flareGunHeld|639.4922|94.5816|-713.9479|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|hammer|567|flareGunHeld|639.5447|94.5612|-713.8934|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|char_flaregun1|2012|flareGunHeld|639.5426|94.5879|-713.9624|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|barrel|1062|flareGunHeld|639.3199|94.6012|-714.0049|0.6825|-0.5554|-0.43|0.2022|0.9963|0.9963|0.9963|28|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0753|93.8615|-713.1651|-0.1134|0.0153|0.1054|0.9878|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0046|94.1836|-713.8964|0.3001|-0.0034|-0.0118|0.9538|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.8845|93.9874|-712.8768|-0.1966|-0.134|-0.1291|0.9627|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0112|94.4487|-713.9116|0.0198|0.0196|-0.7134|0.7002|2|2.5544|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|639.991|93.6449|-714.5063|-0.3601|-0.3579|-0.6224|0.5957|2|2.2649|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.8597|94.2933|-714.2025|0.1079|-0.8808|-0.3003|0.3497|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.0082|94.3349|-713.2513|-0.232|-0.516|0.1345|0.8135|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|640.0332|95.339|-713.6446|0.1755|0.1756|-0.6833|0.6867|2|2.4477|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|638.1938|94.3833|-714.2|0.2992|0.3587|0.111|0.8772|2|2|2|21|0|WeaponRackBuilt(Clone)
mesh|default|376|StickHeld|641.997|94.2348|-713.2141|-0.2679|0.0036|-0.0117|0.9634|2|2|2|21|0|WeaponRackBuilt(Clone)
```

`flareGunHeld` in the replay's lists:

round38-20261226-030850, replay-stands.txt:

```
mesh|trigger|172|flareGunHeld|639.4918|94.5812|-713.9468|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x14
mesh|hammer|567|flareGunHeld|639.5444|94.5608|-713.8928|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x14
mesh|char_flaregun1|2012|flareGunHeld|639.542|94.5878|-713.9614|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x14
mesh|barrel|1062|flareGunHeld|639.3192|94.6005|-714.0039|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x14
```

round38-20261226-030850, replay-back.txt:

```
mesh|trigger|172|flareGunHeld|639.4918|94.5812|-713.9468|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|hammer|567|flareGunHeld|639.5444|94.5608|-713.8928|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|char_flaregun1|2012|flareGunHeld|639.542|94.5878|-713.9614|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|barrel|1062|flareGunHeld|639.3192|94.6005|-714.0039|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
```

round38-20261226-040637, replay-stands.txt:

```
mesh|trigger|172|flareGunHeld|639.4918|94.5812|-713.9468|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x6
mesh|hammer|567|flareGunHeld|639.5444|94.5608|-713.8928|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x6
mesh|char_flaregun1|2012|flareGunHeld|639.542|94.5878|-713.9614|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x6
mesh|barrel|1062|flareGunHeld|639.3192|94.6005|-714.0039|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building   x6
```

round38-20261226-040637, replay-back.txt:

```
mesh|trigger|172|flareGunHeld|639.4918|94.5812|-713.9468|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|hammer|567|flareGunHeld|639.5444|94.5608|-713.8928|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|char_flaregun1|2012|flareGunHeld|639.542|94.5878|-713.9614|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
mesh|barrel|1062|flareGunHeld|639.3192|94.6005|-714.0039|0.6825|-0.5554|-0.4302|0.2018|0.9963|0.9963|0.9963|28|0|ForestOverlay_Building
```

## 3. The three .run files

Not there any more. Neither report folder holds a .run or .run.fpk, and the game copy's runs folder has none from this round. The `e2e-r38-*.json` files in the folders hold the round's own times and places, not the recording. So no lines from them.

## 4. The replay's log lines

log.txt of both plays has none of the five prefixes: it holds the bridge's talk and the verdicts. The lines below are from the game's own log of the second play (`040637`), `LogOutput-2026-12-26_04-06-47.log` in the game copy. The first play's game log is gone (only the last ones are kept).

```
Replay props: watching bombs and explosions.
Replay things: watching ThrowProjectile, FireRangedWeapon, FakeDrop, PutDown, Explosion, goBurntRagdoll, dieExplode, CutDown, InventoryItemView.OnItemDropped, Molotov.Start, FlareWeapon.Awake, logChecker.enableSpawnedfromTree; not found: MultiThrowerProjectile.InitProjectile.
Replay world: watching (11/11).
Replay parts: watching 68 of 68 kinds (62 calls).
Replay buildings: every building near the runner goes into the run.
Replay buildings: watching blueprints placed, structures finished, the logs of 20 kinds.
Replay buildings: ready for a run in 21.0 ms.
Replay buildings: ready to read one in 3.7 ms.
Replay world: the run recorded 0 change(s) and 20 moving part(s) of the world.
Replay buildings: the run recorded 21 building(s), 396 mesh(es), 475 change(s).
Replay buildings: 21 of the run's 21 building(s) with 396 mesh(es) made in 23 ms, 21 that stand here are not drawn meanwhile.
Replay parts: the run moved 20 part(s) of the world, 20 found here now, 0 of its building(s) stand in, 0 rack(s) and garden(s) changed.
Replay world: the game's time follows the replay (was x1).
Replay world: the watcher's own stood still for 3.2 s of the game's time, 42 on a fire or rack, 0 effigies, 30 call(s) put off.
Replay world: the game's time is its own again (x1).
Replay world: the run recorded 0 change(s) and 21 moving part(s) of the world.
Replay buildings: the run recorded 12 building(s), 324 mesh(es), 364 change(s).
Replay buildings: 12 of the run's 12 building(s) with 324 mesh(es) made in 18 ms, 11 that stand here are not drawn meanwhile.
Replay parts: the run moved 21 part(s) of the world, 21 found here now, 0 of its building(s) stand in, 0 rack(s) and garden(s) changed.
Replay world: the game's time follows the replay (was x1).
Replay world: the watcher's own stood still for 1.7 s of the game's time, 42 on a fire or rack, 0 effigies, 30 call(s) put off.
Replay world: the game's time is its own again (x1).
Replay world: the run recorded 1 change(s) and 2 moving part(s) of the world.
Replay buildings: the run recorded 11 building(s), 190 mesh(es), 334 change(s).
Replay buildings: 2 placed or finished in the run; reading them took 0.14 ms at the most in a frame.
Replay world: the run changed 1 pickup(s), 0 bush(es), 0 tree(s); 1 found here now (0 pickup(s) by their scene object), 0 trunk(s) fall.
Replay buildings: 11 of the run's 11 building(s) with 190 mesh(es) made in 16 ms, 9 that stand here are not drawn meanwhile.
Replay parts: the run moved 2 part(s) of the world, 2 found here now, 1 of its building(s) stand in, 0 rack(s) and garden(s) changed.
Replay world: the game's time follows the replay (was x1).
Replay world: the watcher's own stood still for 7.7 s of the game's time, 42 on a fire or rack, 0 effigies, 30 call(s) put off.
Replay world: the game's time is its own again (x1).
```

In the same log, about the flare gun (the state loaded in the run, step 2l), cut at 260 characters:

```
[Info   :ForestOverlay] Savestate restore 'e2e-r38-mid' in place: done in 172 ms, identifiers 264 -> 269, deleted 0 not in the save, removed 1 item(s) made since the capture (FlareGun x1), 'not found' 0, problems 0, streaming force-unloaded (its asset clean-up
[Info   :ForestOverlay] Savestate restore start state of 'e2e-r38-loaded' in place: done in 273 ms, identifiers 264 -> 269, deleted 0 not in the save, removed 2 item(s) made since the capture (FlareGun x1, Feather x1), 'not found' 0, problems 0, streaming forc
[Info   :ForestOverlay] Savestate restore 'the watcher's own game' in place: done in 170 ms, identifiers 269 -> 264, deleted 5 not in the save (WeaponRackBuilt(Clone), WeaponRackBuilt(Clone)/Slot, WeaponRackBuilt(Clone)/Slot, WeaponRackBuilt(Clone)/Slot, Weapo
[Info   :ForestOverlay] Savestate restore start state of 'e2e-clean' in place: done in 173 ms, identifiers 264 -> 265, deleted 4 not in the save (Ghost_LogCabin(Clone), Ghost_LogCabin(Clone)/Trigger, LeafHutBuilt(Clone), LeafHutBuilt(Clone)/HomeIconTrigger), r
```
