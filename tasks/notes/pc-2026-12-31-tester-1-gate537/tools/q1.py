import re
LINE=g.mod("commandline")
def pretype(sid): g.run("call %s %s.TogglePanel"%(e2e.PLUGIN,LINE),"wait 0.4",'call %s %s._s.Type "watch %s"'%(e2e.PLUGIN,LINE,sid),"wait 0.3")
def lines_ps():
    return ["type ParticleSystem 9999 max=2000"]
def try2(tag,sid,stay,p,near=6,douse=2,replayed=None):
    g.run("tp %.2f %.2f %.2f 270"%tuple(p),"wait 1.5")
    h,at=male(near); show("male",h,at); m=r.mark(); pretype(sid); face_to=None
    t0=time.time(); a=g.run("set %s EnemyHealth.douseMult %d"%(h,douse),"call %s EnemyHealth.Burn"%h,"wait 0.6","shot t130-%s-lit"%tag,"wait 0.1","call %s %s.Enter false"%(e2e.PLUGIN,LINE),errors_ok=True)
    show([(q.cmd[:45],q.error or " ".join(q.lines)[:60]) for q in a]); show("batch took %.1f s"%(time.time()-t0))
    r.until("replay on",lambda:x.on(r),30); t1=time.time(); show("WATCH on %.1f s after the light"%(t1-t0))
    for w in stay:
        while time.time()-t1<w: time.sleep(.03)
        F=ps(); T=x.get(r,"_clock.T"); pic("%s-%g"%(tag,w)); show("+%.1f s, %.1f from the light"%(w,time.time()-t0),"T",T,"enemies",[(e[0],[round(v,1) for v in e[1]]) for e in enemies()],"fires",F)
    x.leave(r); show("left %.1f s after the light"%(time.time()-t0))
    for k in range(4):
        F=ps(); pic("%s-after%d"%(tag,k)); show("after, %.1f s from the light"%(time.time()-t0),"enemies",[(e[0],[round(v,1) for v in e[1]]) for e in enemies()],"animals",wild(),"fires",F); time.sleep(3 if k<3 else 0)
    show("log",bad(m)); return h
def wild(): return [(a[0],[round(v,1) for v in a[1]]) for a in s.nearest(r,"animalHealth",200)[:8]]
def own(tag,sid,p,stay,near=8):
    """a living cannibal near, WATCH, leave"""
    g.run("tp %.2f %.2f %.2f 270"%tuple(p),"wait 1"); h,at=male(near); m=r.mark(); pretype(sid); pic(tag+"-before"); w0=wild()
    show("male",h,at,"animals",w0); where=lambda: [round(v,2) for v in e2e.parse_vec(g.get(h,"Transform.position"))]
    g.run("call %s %s.Enter false"%(e2e.PLUGIN,LINE)); r.until("replay on",lambda:x.on(r),30); t1=time.time()
    for w in stay:
        while time.time()-t1<w: time.sleep(.03)
        pic("%s-%g"%(tag,w)); show("+%.1f s T"%(time.time()-t1),x.get(r,"_clock.T"),"male",g.run("get %s Transform.position"%h,"get %s GameObject.activeInHierarchy"%h,errors_ok=True)[0].lines)
    x.leave(r); show("left")
    for k in range(4):
        pic("%s-after%d"%(tag,k)); show("after",k,"male",g.run("get %s Transform.position"%h,errors_ok=True)[0].lines,"me",x.here(r),"enemies",enemies()[:5],"animals",wild()); time.sleep(2)
    show("log",bad(m)); return h
x.ends_with_step(r)
