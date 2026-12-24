from h import *
LP="static:TheForest.Utils.LocalPlayer"; p=os.path.getsize(q.LOG)
R(["press Build","wait 1"]); gs=re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\(",R(["type Craft_Structure 40"]),re.M); print(gs[:3])
if gs: print(re.findall(r".*rror.*",R(["call %s Craft_Structure.Build"%gs[0][0],"wait 1"])))
x,y,z=eval(P()); A=("male","armsy","vags","fat","baby")
def al(): return re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\(",R(["type EnemyHealth 80"]),re.M)
seen=set()
for a in A:
    t=R(["set #8740 spawnMutants.amount_%s 1"%a,"call static:UnityEngine.Object Instantiate #8740 %.1f,%.1f,%.1f 0,0,0"%(x-9,y+1,z+6),"set #8740 spawnMutants.amount_%s 0"%a,"wait 2.5"]); print(a,re.findall(r".*rror.*",t)[:2])
    l=al(); print("  ",l[:5]); S("k_"+a,w=700)
    for h,_ in l:
        if h not in seen: seen.add(h); R(["set %s EnemyHealth.Health 1"%h,"call %s EnemyHealth.Hit 5"%h])
R(["wait 2"]); print("\n".join(l[:200] for l in log(p,r"xception|flagged|Game event")))
