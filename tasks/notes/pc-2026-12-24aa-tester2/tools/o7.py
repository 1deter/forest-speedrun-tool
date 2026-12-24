from ob import *
m=t.log.mark()
def show_(k): 
    global m
    print("--",k); print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|valid|VALID|xception",l))); m=t.log.mark()
show(R(probe("Stand",643,-706,0),"wait .5",probe("Build",642.98,-700,3),"wait 1.2","shot k0",probe("Stand",659,-636,0),"wait .4",probe("Build",659,-630.3,3),"wait 1.2")); show_("wall pieces")
print([l[:110] for l in R("type Craft_Structure 40 max=20")[0].lines])
show(R(probe("Stand",655,-722,180),"wait .7",probe("Make","Floor"),"wait 1","shot k1"))
g=R("find Ghost_Ex_Floor 30 max=3")[0].lines; print(g[:3]); h=re.search(r"#-?\d+",g[0]).group(0)
print("\n".join(R("inspect "+h)[0].lines)[:900]); print("\n".join(l[:120] for l in R("fields %s FloorArchitect"%h)[0].lines[:60]))
sheet(["k0","k1"],2,"o7.jpg")
