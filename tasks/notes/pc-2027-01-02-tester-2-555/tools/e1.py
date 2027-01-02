# T-1226 1: a tree felled and a fern cut in a run some 810 m from the spot; the tree by its LOD_Trees' own near view
R30=r.shared("30_plants_trees"); R31=r.shared("31_far_things"); FERN=(436.8,72.6,90.1); TREE=(428.73,66.21,87.68); said_=[]
def fell2(r,out):
    g.run(R31.at(FERN,253),"wait 6"); lod=S.nearest(r,"LOD_Trees",20); h=None
    lod=[a for a in lod if e2e.dist(a[1],TREE)<1]
    for i in range(12):
        q=" ".join(g.run("get %s LOD_Trees.CurrentView"%lod[0][0],errors_ok=True)[0].lines); m_=re.search(r"#-?\d+",q.split("=",1)[-1])
        if m_ and "TreeHealth" in q: h=m_.group(0); break
        g.run("wait 1")
    said_.append(("view",q[:160],i))
    if not h: return
    S.moment(r,out,"tree-stands"); said_.append([str(c.error or c.lines)[:120] for c in g.run("call %s TreeHealth.Hit"%h,"wait 0.8",errors_ok=True)][:1])
    left=S.nearest(r,"TreeHealth",16,"Cut") or [q for q in S.nearest(r,"TreeHealth",16) if q[0]!=h]; said_.append(("cut",left[:3]))
    if not left: return
    g.run(*["call %s TreeHealth.Hit"%left[0][0]]*4,errors_ok=True); g.run("wait 1"); S.moment(r,out,"tree-falls"); g.run("wait 5"); S.moment(r,out,"tree-down"); out["tree"]=True
CUT="t1226-cut4"; o=S.film(r,CUT,[(1.5,fell2,None),(0,R30.cut_one("fern","CutBush2","fern","CutBush2.Hit 8",places=(FERN,)),None),(0,("wait 0.5",),"end")],state={"hands":True})
show(said_); show("tree",o.get("tree"),"cut",o.get("cut"),{k:round(v["t"],1) for k,v in o["at"].items()})
