con=g.run("type DebugConsole 99999 all max=2",errors_ok=True)[0].lines; show(con[:2])
kh=re.search(r"#-?\d+"," ".join(con)); show([q.error or q.lines[:2] for q in g.run("members DebugConsole _spawnanimal","call %s DebugConsole._spawnanimal deer"%(kh.group(0) if kh else "player"),errors_ok=True)])
def far(): return {a[0]:tuple(round(v,1) for v in a[1]) for a in s.nearest(r,"animalHealth",400)}
def moves(sec):
    a=far(); e0=dict(enemies()); time.sleep(sec); b_=far(); e1=dict(enemies())
    return "animals %d, moved %s; enemies %d, moved %s"%(len(b_),[(k,round(e2e.dist(a[k],b_[k]),1)) for k in b_ if k in a and e2e.dist(a[k],b_[k])>.2],len(e1),[(k,round(e2e.dist(e0[k],e1[k]),1)) for k in e1 if k in e0])
h=placed(6,-9); show("before",moves(1.5)); a0=far()
g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]-8,P1[1]-1,P1[2])); m=r.mark(); pretype("e2e-fireB"); pic("bH-before"); L=g.run("get %s Transform.position"%h,"call %s %s.Enter false"%(e2e.PLUGIN,LINE)); show(L[0].lines)
r.until("replay on",lambda:x.on(r),30); t1=time.time()
for w in (0.3,3,6):
    while time.time()-t1<w: time.sleep(.03)
    pic("bH-%g"%w); show(w,x.get(r,"_clock.T"),"male",g.run("get %s Transform.position"%h)[0].lines,"drawn enemies",[q[:60] for q in drawn() if "Dummy" not in q],moves(.5))
g.run("call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod("practicerun"))); t2=time.time()
for k in range(6): show("%.1f s after"%(time.time()-t2),g.run("get %s Transform.position"%h,"get %s EnemyHealth.enabled"%h,errors_ok=True)[0].lines); time.sleep(.1)
face0=e2e.parse_vec(g.get(h,"Transform.position")); me=x.here(r); import math
g.run("tp %.2f %.2f %.2f %.0f"%(me[0],me[1]+.05,me[2],math.degrees(math.atan2(face0[0]-me[0],face0[2]-me[2]))%360)); pic("bH-after"); show("drawn",drawn()[:3]); show(moves(2)); show("animals gone",[k for k in a0 if k not in far()]); show(bad(m))
