import quick as q,re,time,sys
out=open("../notes/pr107-step4-88a778ee.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n")
from mk import mk
LP="static:TheForest.Utils.LocalPlayer"
def ls(c):
    t=q.bridge([c]); return [(h,p,x) for h,p,x,e in re.findall(r"(?m)^(#-?\d+)  (.+?)  \(([^)]*)\)([^\n]*)$",t) if "inactive" not in e]
def cnt():
    r={n:len(ls("find %s 60 all max=300"%n)) for n in ("SpearThrown","Log(Clone)","Stick_Dynamic","Limb","Sapling1_Cut","PineTree")}
    r["cannibals"]=int(q.num([l for l in q.bridge(["get static:Scene MutantControler.activeCannibals.Count"]).splitlines() if " = " in l])); r["thrown spears"]=len([x for x in ls("find spear 60 all max=300") if not x[1].startswith(("player/","INVENTORY","spearHeld"))]); r["bodies"]=len(ls("find dead 60 all max=99")); return r
where,sap=sys.argv[1],sys.argv[2]=="sap"
q.bridge(["tp "+where,"wait 6"]); s=mk("t1-"+("sap" if sap else "tree"),[],None); q.bridge(["restart "+s,"wait 3"]); say("== %s captured: %s"%(where,cnt()))
if sap:
    b=[x for x in ls("type CutBush2 40 max=30") if "apling" in x[1]]; say("cut %s"%(b[:1],)); q.bridge(["call %s CutBush2.Hit 8"%b[0][0],"wait 1.5"])
else:
    q.bridge(["call %s Inventory.Equip 56 false"%LP,"wait 2","hold AltFire 2","wait 0.8","press Fire1 5","wait 2"])
    t=ls("type TreeHealth 40 max=1")[0]; e=ls("type EnemyHealth 600 max=1")
    q.bridge(["call %s TreeHealth.Hit"%t[0]]); v=[x for x in ls("type TreeHealth 40 max=1")][0]
    q.bridge(["call %s TreeHealth.Hit"%v[0]]*5); 
    if e: say("kill "+e[0][1]); say(str([l for l in q.bridge(["call %s EnemyHealth.Die"%e[0][0]]).splitlines() if "ie" in l][:3]))
    q.bridge(["wait 7"])
q.bridge(["shot s4-made","wait 0.3"]); say("after: %s"%cnt())
p=__import__("os").path.getsize(q.LOG)
for i in (1,2): q.bridge(["restart "+s,"wait 4","shot s4-back%d"%i,"wait 0.3"]); say("restart %d, 4 s on: %s"%(i,cnt()))
for l in q.log_since(p).splitlines():
    if re.search("Exception|after restoring|in place: done",l): say("  "+l[30:400])
