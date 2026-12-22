import quick as q,re
exec(open("step4b.py").read().split("def cnt")[0].split("where,sap")[0])
from mk import mk
q.bridge(["tp -141 171 635","wait 6"]); s=mk("t1-cann",[],None); A="get static:Scene MutantControler.activeCannibals.Count"
n=lambda:int(q.num([l for l in q.bridge([A]).splitlines() if " = " in l]))
R=lambda:len([x for x in ls("find ragdoll 60 all max=99")])+len([x for x in ls("type CoopMutantDummyToken 60 max=99")]); D=lambda:[x[1][:50] for x in ls("find _dead 40 all max=20")+ls("find Dummy 40 all max=20")]
say("== cannibal camp captured: %d cannibals, dead %s"%(n(),D()))
e=[x for x in ls("type EnemyHealth 60 max=9") if "Clone" in x[1]][0]; say("kill %s %s"%(e[1],e[2])); t=q.bridge(["call %s EnemyHealth.Die"%e[0],"wait 4","shot s4c-made","wait 0.3"]); say(" ".join(l for l in t.splitlines() if "Die" in l)[:160]); say("after: %d cannibals, dead %s"%(n(),D()))
import os; p=os.path.getsize(q.LOG)
for i in (1,2): q.bridge(["restart "+s,"wait 4","shot s4c-back%d"%i,"wait 0.3"]); say("restart %d, 4 s on: %d cannibals, dead %s"%(i,n(),D()))
for l in q.log_since(p).splitlines():
    m=re.search("bodies: [^|]*",l); 
    if m: say("  "+m.group(0))
    if re.search("Exception|after restoring",l): say("  "+l[30:330])
