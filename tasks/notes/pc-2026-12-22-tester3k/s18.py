"""s18.py: a run with a hit, a blast, frost, low health, a dive in a pond, bloody skin, wounds and cold skin; effects logged as drawn, looks listed"""
import recx,os
P="call static:RD534Pv "; ST="static:TheForest.Utils.LocalPlayer Stats."; F="s18_look.txt"
for f in (F,"s18_live.txt"):
    if os.path.exists("../out/"+f): os.remove("../out/"+f)
N=lambda s:P+"Note "+s; G=lambda o:"set static:Cheats GodMode "+o
L=["axis Vertical 1 0.15","wait 0.5",P+"On s18_live.txt","set %sHealth 100"%ST,G("false"),N("HIT"),P+"Do Hit 30,true,Physical","wait 0.35","shot l18hit","wait 1.7","set %sHealth 100"%ST,N("BLAST"),P+"Do Explosion 5","wait 0.3","shot l18blast","wait 0.5","shot l18blast2","wait 4",G("true"),"set %sHealth 100"%ST,
 N("FROST"),P+"Cold 0.3","wait 1",P+"Cold 0.7","wait 1.2","shot l18frost",P+"Cold -1","wait 2",G("false"),N("GREY"),"set %sHealth 9"%ST,"wait 1.2","shot l18grey","set %sHealth 100"%ST,G("true"),"wait 0.8",
 N("DIVE"),"tp 728 50 -477 0","wait 1.5","shot l18lake","wait 1.5","shot l18lake2",N("OUT"),"tp 650 95.3 -690 0","wait 1.5",
 P+"Bloody","wait 1","shot l18bl",P+"Look false %s blood"%F,P+"Wound 0.8","wait 0.8",P+"Look false %s wound"%F,P+"Cold 0.02","wait 1.5",P+"Look false %s cold"%F,P+"Cold -1",P+"FxNow","tp 650 96 -664 0","wait 1",P+"Off"]
r=recx.rec("s18",L,timeout=80)
for c,t in r:
    if "Pv" in c and "Note" not in c or "rror" in t: print(c[-40:],"=>",t[:200])
t=open("../runs/s18.run",encoding="utf-8").read().splitlines()
for p in ("la|","lp|","lk|","ls|","sx|"): print(p,sum(x.startswith(p) for x in t),sum(len(x)+1 for x in t if x.startswith(p)))
