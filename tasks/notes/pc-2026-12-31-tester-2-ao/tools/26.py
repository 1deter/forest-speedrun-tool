m=r.mark(); x.leave(r); x.ask(r,"e2e-tao-c5"); t0=time.time()
while vals("get %s._camOn"%RU)[0]!="True" and time.time()-t0<30: pass
s.hold(r); a=st(); show("paused at once",a,world(10)); c=st(); show("whole",round(float(c["time"])-float(a["time"]),2),c); r.shot("26-a"); A=s.known(r,"e2e-tao-c5")["at"]; g.run(*jump(A["cave-5"]["t"]),"wait 1.5"); r.shot("26-own"); show("own picture",lum("run-cave-5"),lum("26-own")); x.leave(r); show(errs(m))
def into(r,out): d.walk_in(r); d.through(r); show("inside",d.here(r),d.in_cave(r))
out=s.film(r,"e2e-tao-w",[(1.5,None,"surface"),(0,into,"inside"),(0,("wait 8",),"later"),(0,("wait 0.5",),"end")]); show({k:(round(v["t"],2),v["camera"]) for k,v in out["at"].items()},[lum("run-"+k) for k in out["at"]]); fresh(); x.calm(r)
