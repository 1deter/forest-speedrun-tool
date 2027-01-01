es=enemies(5000); show("all bodies now",len(es),sorted(set(tuple(round(c,-1) for c in p) for h,n,p in es))[:14])
far=[l.strip()[:100] for l in g.run("type spawnMutants 400 max=40")[0].lines if "ave" in l and not re.search(r"\(-553",l)]; show("cave spawners farther off",len(far),far[:14])
at_=[tuple(float(v) for v in S.PLACE.search(l).groups()) for l in far if S.PLACE.search(l)]; t_=[p for p in at_ if 130<e2e.dist(p,CV)<330][:1]
if t_:
    g.run("tp %.1f %.1f %.1f"%(t_[0][0],t_[0][1]+1,t_[0][2]),"wait 8",errors_ok=True,timeout=60); show("gone to",t_[0],"IsInCaves",S.value(g.run("get static:TheForest.Utils.LocalPlayer IsInCaves")[0]),"there",[(n[:16],round(e2e.dist(p,t_[0]))) for h,n,p in enemies(90)],caves()); pic("c13-far")
# step 4: a RESTART that waits for the first move
g.run("release all","restore %s-src load"%SV,"wait 6",errors_ok=True,timeout=300); world("full"); 
if any("Skinny" in s_[0] for s_ in spawners()):
    slay(skin()); g.run("wait 8"); mk=r.mark(); g.run("release all","select "+SV); g.run("restart "+SV,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 1"); world("WAIT"); show(members()); kinds(); pic("c13-wait")
    g.run("axis Vertical -1 0.1","wait 3"); world("3 s after the move"); show("   log",re.findall(LOGX+r"|\d+ of another kind.{0,60}",r.said(mk)),errs(mk)[:3])
show("errors whole log",errs(0)[:6] if True else 0)
