W="e2e-fireA"
out=s.film(r,W,[(20,("wait 0.1",),"t20")],state={"hands":True})
show("film", out["at"], out["said"][-3:]); x.ends_with_step(r)
p=out["place"]; g.run("tp %.2f %.2f %.2f 270"%tuple(p),"wait 1.5")
def try1(tag,stay):
    h,at=male(); show("male",h,at); m=r.mark(); fa(h); t0=time.time(); g.run("wait 0.6"); pic(tag+"-lit"); show("lit",ps())
    x.ask(r,W); r.until("replay on",lambda:x.on(r),30); show("WATCH on %.1f s after the light"%(time.time()-t0)); t1=time.time()
    for w in stay:
        while time.time()-t1<w: time.sleep(.05)
        pic("%s-%g"%(tag,w)); show("+%.1f s in the replay"%(time.time()-t1), "T", x.get(r,"_clock.T"), "enemies", [(e[0],[round(v,1) for v in e[1]]) for e in enemies()], "fires", ps())
    x.leave(r); show("left %.1f s after the light"%(time.time()-t0))
    for k in range(3):
        pic("%s-after%d"%(tag,k)); show("after, %.1f s from the light"%(time.time()-t0),"enemies",len(enemies()),"fires",ps()); time.sleep(5 if k<2 else 0)
    show("log",[l for l in r.said(m).splitlines() if "Replay actors" in l or "Exception" in l or "[Error" in l][-8:])
try1("s1a",(0.3,2,4,7,10,14))
