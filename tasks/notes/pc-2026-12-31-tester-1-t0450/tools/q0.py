TAG=""; S="e2e-t450a"; LOOSE=r"(Club|Stick|Rock)_Dynamic"; f=x.first(r)
def loose(near=14):
    o=[]
    for l in g.run("roots max=6000",errors_ok=True)[0].lines:
        k=re.search(LOOSE,l); h=re.search(r"#-?\d+",l); p=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",l)
        if k and h and p and "inactive" not in l:
            at=tuple(float(v) for v in p.groups())
            if e2e.dist(at,P1)<near: o.append((k.group(1),h.group(0),at))
    return sorted(o)
def check(tag,want=None):
    """what lies there, each with its distance from the captured place"""
    L=loose(); w=dict(want or HOME); got=[(k,h,round(min([e2e.dist(p,q) for kk,q in w.items() if kk==k] or [99]),2)) for k,h,p in L]
    ok=sorted(k for k,_,_ in got)==sorted(w) and all(d<=.1 for _,_,d in got); show("CHECK",tag,"OK" if ok else "**NOT AS WANTED**",got); return ok
def logs(m,tag=""): show("LOG",tag,*["\n  "+l.split("] ",1)[-1][:420] for l in r.said(m).splitlines() if re.search(r"made since|re-made|Load timing|Exception|\[Error|\[Warning",l)])
def restart(tag,sid=None,want=None,p=True):
    m=r.mark(); g.run("restart "+(sid or S),timeout=120); r.until("the wait",lambda:f.holding(g),60); time.sleep(.8); ok=check(tag,want)
    if p: look(tag)
    logs(m,tag); return ok
def quick(name,tag,want=None):
    m=r.mark(); g.run("restore "+name,timeout=120); time.sleep(1); ok=check(tag,want); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.3",*s.tilt(30)); g.run("wait 0.3"); pic(tag.replace(" ","-")); logs(m,tag); return ok
def full(name,tag,want=None):
    if f.holding(g): f.move(g)
    m=r.mark(); t0=time.time(); g.run("restore "+name+" load",timeout=300); r.until("in the world",lambda:e2e.in_game(g),90); time.sleep(3); r.cheats(GodMode=True,NoEnemies=True)
    ok=check(tag,want); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.3",*s.tilt(30)); g.run("wait 0.3"); pic(tag.replace(" ","-")); show("took %.1f s"%(time.time()-t0)); logs(m,tag); return ok
def amounts(): return {n:s.many(r,i) for n,i in(("Club",96),("Stick",57),("Rock",53))}
def take(kind):
    """with the game's own Take, from each side in turn until the bag has one more and it is gone from the ground"""
    if f.holding(g): f.move(g)
    c=[q for q in loose() if q[0]==kind]; i={"Club":96,"Stick":57,"Rock":53}[kind]
    if not c: show("nothing to take",kind); return False
    h=c[0][1]
    if kind=="Club": g.run(*s.STASH,errors_ok=True)
    g.run("call %s Inventory.RemoveItem %d %d true true"%(s.ME,i,1 if kind=="Club" else 5),"wait 0.5",errors_ok=True); a=amounts()[kind]
    for n,(dx,dz,yaw,p) in enumerate(((1.3,0,270,50),(-1.3,0,90,50),(0,1.3,180,50),(0,-1.3,0,50),(1.7,0,270,42),(-1.7,0,90,42),(0,1.7,180,42),(0,-1.7,0,42))):
        at=[q[2] for q in loose() if q[1]==h][0]
        g.run("tp %.2f %.2f %.2f %d"%(at[0]+dx,95.0,at[2]+dz,yaw),"wait 0.4",*s.tilt(p)); g.run("wait 0.3"); g.run("hold Take 0.3","wait 0.8")
        if h not in [q[1] for q in loose()]: break
    b=amounts()[kind]; ok=h not in [q[1] for q in loose()] and b==a+1; pic("took-"+kind+TAG); show("TAKE",kind,"taken" if ok else "**NOT TAKEN**","try %d, bag %s -> %s"%(n+1,a,b)); return ok
def drop(item,dx,dz):
    had={h for _,h,_ in loose(30)}; g.run("call %s Inventory.FakeDrop %d null"%(s.ME,item),"wait 1"); n=[q for q in loose(30) if q[1] not in had]
    for _,h,_ in n: g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,P1[1]+.15,P1[2]+dz))
    return n
