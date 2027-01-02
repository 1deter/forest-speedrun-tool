def gv(h,p): 
    q=g.run("get %s %s"%(h,p),errors_ok=True)[0]; return None if q.error else S.value(q)
def asks(h):
    o=[]
    for f in ("_requiredIngredients","_presentIngredients"):
        n=gv(h,"Craft_Structure.%s.Count"%f) or gv(h,"Craft_Structure.%s.Length"%f); k=int(n) if n and n.isdigit() else 0
        o.append((f[1:8],n,[(gv(h,"Craft_Structure.%s[%d]._itemID"%(f,i)),gv(h,"Craft_Structure.%s[%d]._amount"%(f,i))) for i in range(min(k,6))]))
    return o
def read(tag,near=12):
    roots=[v.split()[0] for v in (l.strip() for l in g.run("find WallChunkGhost",errors_ok=True)[0].lines) if re.match(r"#-?\d+\s+WallChunkGhost\b",v)]
    bp=[v.split()[0] for v in (l.strip() for l in g.run("find Ghost_Ex_WallDefensiveChunkReinforcement",errors_ok=True)[0].lines) if v.startswith("#")]
    gh=[(q[1][-60:],asks(q[0])) for q in ghosts(near)]; show(tag,"| blueprint",bp,"roots",roots,"|",gh); return gh
def setup(name,tries=1):
    b.clean(r); z=up("WallDefensive",660.0,-712.0,half=3); g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5)); ln(P_("Make",WDR),"wait 1","press Build 3","wait 1.5")
    yy=nums(g.run("get %s Transform.position"%LP)[0])[1]; return (660.0,yy,-716.5)
def fin(r_,o): o["b"]=ln(P_("Build",660,-712,4),"wait 1.2"); o["t3"]=things()
def rl(k): return [l[21:420] for l in r.said(k).splitlines() if "in place: done" in l or "standing blueprint" in l or "Full load" in l]
def rs(name,how="restart"):
    k=r.mark(); q=ln("%s %s"%(how,name),"wait 2.5",t=200); show(how,q[0][:80],"|",rl(k),errs(k)[:6])
def nroots(): return len([1 for l in g.run("find WallChunkGhost",errors_ok=True)[0].lines if re.match(r"\s*#-?\d+\s+WallChunkGhost\b",l)])
