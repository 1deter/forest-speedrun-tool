# T-2287 4's replay, and 5's read to the end with the arms' flames too
def rep(sid,o_,what,t,sec):
    mk=r.mark(); b_,cf=track(sid); show(sid,"lit",o_["lit"],"killed",o_["kill"],b_,cf); S.show(r,sid); S.view(r,"FirstPerson"); rp=[]; g.run(*S.stand(r,t)); g.run("call %s._clock.TogglePause"%RC); z=time.time()
    while time.time()-z<sec: rp.append(flames(CK,what=what))
    S.hold(r); show("replay (time, flames, particles)",[(u[0],len(u[1]),[v[4] for v in u[1]]) for u in rp])
    for t_,f in o_["o"]:
        u=min(rp,key=lambda v: abs(v[0]-t_)); show("run",t_,len(f),"on",sorted({str(v[5])[-40:] for v in f})[:3],"replay",u[0],len(u[1]),near(f,u[1]),[v[4] for v in f]) if abs(u[0]-t_)<.4 else 0
    S.played(r,o_["at"]["body"]["t"],1.5); r.shot("rp"); small("rp",sid+"-rep"); x.leave(r); g.run("wait 0.4"); show("left",[l[:90] for l in g.run("find EnemyFire 300 max=60",errors_ok=True)[0].lines if "ForestOverlay" in l][:3],errs(mk)[:3])
O4=S.known(r,"e2e-s25-onbody"); rep("e2e-s25-onbody",O4,"CreepyFireBody",O4["kill"]-.5,7); O5=S.known(r,"e2e-s25-cann"); rep("e2e-s25-cann",O5,"EnemyFire",14.5,7.5)
