t0=time.time(); exec("def back"+open("C:/ForestCopies/mj/t/c5.py").read().split("def back")[1].split("\nout()")[0])
if f.holding(g): g.run("axis Vertical -1 0.1","wait 1")
def all_(): return [l.strip()[:90] for l in g.run("type EnemyHealth 900 max=40")[0].lines if "EnemyHealth" in l or re.match(r"\s*#",l)]
h=thin(); slay(h); g.run("wait 6"); g.run("release all","tp 545 56 -13 270",errors_ok=True,timeout=100); mk=r.mark()
for k in range(5):
    g.run("wait 10"); a=all_(); show("  out",10*(k+1),"s, bodies in 900 m",len(a),a[:2])
    if len(a)>3: break
back("killed, the surface families there, Quick load"); show("bodies",len(all_()))
sp=[]
for l in g.run("type spawnMutants 700 max=90")[0].lines:
    h_=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
    if h_ and a and "ave" in h_.group(2): p_=tuple(float(v) for v in a.groups()); sp.append((round(e2e.dist(p_,CV)),h_.group(2)[:26],p_))
show("cave spawners by distance",sorted(sp)[:14]); show(gerr(mk),round(time.time()-t0))
