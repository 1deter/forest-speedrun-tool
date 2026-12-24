"""WATCH run B: same recorder, shots at the run's times"""
import sys; sys.argv=["fa","x"]
from fa import *; from bur import B; import z as Zz, json
OU="C:/ForestCopies/t70/out"; S=json.load(open(OU+"/rb.json"))
m0=Zz.mark(); R_("tab close","select e2e-burnP","restart e2e-burnP","waitidle 30",timeout=60); Zz.cmpbest(); Zz.watch(); Zz.R("set %s %s._camView FirstPerson"%(P,M)); print(B("Rec %s/rb_rep1.txt 729 -664 16 0.1"%OU))
Zz.seek(0); Zz.play(); two=False
for n,at in S:
    if at>38 and not two: 
        while Zz.T()<38.6: time.sleep(.05)
        B("Stop"); B("Rec %s/rb_rep2.txt 591 -538 16 0.1"%OU); two=True
    while Zz.T()<at-.03: time.sleep(.01)
    R_("shot rr_"+n)
B("Stop"); print("T",Zz.T()); shots(OUT,["rr_"+n for n,_ in S]); import shutil
for n,_ in S: shutil.move(str(OUT/("rr_%s.png"%n)),OU+"/rr_%s.png"%n)
Zz.since(m0,"Replay fires|xception|not as expected|FoodKeeper|not found|flame|finished here|WARN|Warn")
Zz.sheet([a+n for n,_ in S[:8] for a in("rb_","rr_")],"cmp1.jpg",480,4); Zz.sheet([a+n for n,_ in S[8:] for a in("rb_","rr_")],"cmp2.jpg",480,4)
