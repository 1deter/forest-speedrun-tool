def rd(*ls): return [(q.error or (q.lines or [""])[0]).strip()[:150] for q in g.run(*ls,errors_ok=True)]
def pos(h):
    v=rd("get %s Transform.position"%h)[0]; m=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",v); return tuple(float(z) for z in m.groups()) if m else v
def roots(): return {re.search(r"#-?\d+",l).group(0):l.strip()[:110] for l in g.run("roots max=6000",errors_ok=True)[0].lines if re.search(r"#-?\d+",l)}
def fresh(had,w="."): return {k:v for k,v in roots().items() if k not in had and re.search(w,v)}
def seen(m): return [l.split("] ",1)[-1][:420] for l in r.said(m).splitlines() if re.search("Replay actors|bodies and pieces|Exception|\\[Error",l)]
def view_from(at,pitch=40): g.run("tp %.2f %.2f %.2f 270"%(at[0]+2.6,at[1]+2.2,at[2]),"wait 0.4",*s.tilt(pitch)); g.run("wait 0.5")
CAM="call %s %s._replayCam.Place %%.2f,%%.2f,%%.2f %%d %%d"%(e2e.PLUGIN,g.mod("practicerun"))
def over_(at,up=2.6,back=2.6,pitch=45): g.run(CAM%(at[0]+back,at[1]+up,at[2],pitch,270),"wait 0.4")
DROP="Club_Dynamic|TeethPickup"
def burnkill(near=6,hp=5,wait=25,kind="male"):
    """one of the kind burnt to death: (its body's handle, what came new as {handle: line})"""
    r.cheats(GodMode=True,NoEnemies=False); had=set(roots()); e0={h for h,_ in enemies()}; rr.spawn(r,kind,near)
    r.until("a "+kind,lambda:[e for e in enemies() if e[0] not in e0],20); h=[e for e in enemies() if e[0] not in e0][0][0]; t=time.time()
    g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health %d"%(h,hp),"call %s EnemyHealth.Burn"%h)
    r.until("its body",lambda:fresh(had,r"_Dummy\(Clone\)"),wait); r.cheats(NoEnemies=True); g.run("wait 1.5"); n=fresh(had); show(kind,"dead after %.1f s"%(time.time()-t),"new roots",*["\n  "+v for v in n.values()]); return n
def drops(n): return [k for k,v in n.items() if re.search(DROP,v)]
