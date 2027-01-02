# step 1, second half: a run from a start state with an unfinished one placed by hand (setup's own), finished in it, WATCH
def see(r_,o): g.run(P_("Stand",660,-716.5,0),"wait 0.8",*S.tilt(5))
P0=setup("x"); A3="e2e-s36-start%s"%time.strftime("%M%S"); k=r.mark()
OC=S.film(r,A3,[(1.0,see,None),(0,SN("sblue",660,-712,5),None),(0,("wait 1.5",),None),(0,fin,None),(0,SN("ssticks",660,-712,5),None),(0,("wait 1",),"end")],state={"hands":True},at=P0)
TC={k_:v["t"] for k_,v in OC["lists"].items()}; show(TC,OC.get("b"),OC.get("t3"),rl(k),errs(k)[:5]); k=r.mark()
S.show(r,A3); show("watch",rl(k)); b.same(r,OC,["sblue","ssticks"],"from the start state",base=None); ps=[]
for n in TC: g.run(*S.stand(r,TC[n])); r.shot("c-"+n); ps+=["run-"+n,"c-"+n]
g.run(*S.stand(r,TC["sblue"])); r.shot("c-back"); ps.append("c-back")
grid("t1w",ps,box=(.1,.1,.9,.95)); x.leave(r); read("after leaving"); show(errs(k)[:6])
