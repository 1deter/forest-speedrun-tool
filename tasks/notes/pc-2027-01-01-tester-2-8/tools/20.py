# T-1179: two that sleep at 8 and 16 m: captured, RESTART, a picture, 15 s, a picture, a real W
r.step="20"
def facts(h): return [b.lines[0][-60:].strip() if b.lines and not b.error else None for b in g.run("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,errors_ok=True)]+[st(h)]
c10=r.shared("10_enemies_deaths"); at=c10.here(r); S_="e2e-58-sleep"; show("he stands",at,[(round(d,1),st(h)) for d,h,p in men(70)])
c5.make_state(r,S_,at); mk=r.mark(); q0=men(70)
p=q0[0][2]; yaw=__import__("math").degrees(__import__("math").atan2(p[0]-at[0],p[2]-at[2])); show("the nearest lies to",round(yaw))
g.run("tp %.1f %.1f %.1f 180"%(at[0],at[1]+1,at[2]+20),"wait 1","restart "+S_,timeout=240); r.until("the world's stop",lambda: f.where(g)[3]==0,15); g.run("wait 0.4")
m0=men(70); q=[h for d,h,p in m0]; r.shot("wait0"); f0=[facts(h) for h in q]; time.sleep(15); f1=[facts(h) for h in q]; r.shot("wait15"); m1=men(70)
show("waits",f.holding(g),"count",len(m0),len(m1),"the same over 15 s",f0==f1,[round(h[0],1) for h in m0]); show(f0); show([l[-190:] for l in r.said(mk).splitlines() if "waits with you" in l or "asleep" in l.lower()][:6])
r.real("key",0,"11",0.8); s_=f.where(g)[3]; g.run("wait 1.5"); show("after W: scale",s_,[facts(h) for h in q],"clock",f.number(g.run("get "+f.path(g,"_timer.Run.Recorder.Elapsed"))[0])); r.shot("moves"); show(errs(mk))
