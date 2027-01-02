# T-2889 3: why the chair is not taken every second time: RESTART, then at the chair: free? what its trigger says; Take once, twice, from a step back
g.run("restart e2e-s25-chair","wait 1",timeout=300)
B_=lambda: S.nearest(r,"activateBench",80)[0]; h_,at=B_(); show("bench",h_,at)
def trig(t): q=g.run("fields %s activateBench"%h_,"get %s GameObject.activeInHierarchy"%h_,errors_ok=True); show(t,[l.strip()[:60] for l in q[0].lines][1:14],q[1].lines[:1])
for n in range(3):
    chair(); a=fr_("try %d"%n); 
    if "True" not in a["sitting"]:
        trig("not taken"); r.shot("ch%d"%n); small("ch%d"%n); p=me(); g.run("axis Vertical -1 0.5","wait 0.6"); show("walks back",p,me()); g.run("axis Vertical 1 0.5","wait 1"); show("forward",me()); g.run("press Take","wait 2"); a=fr_("Take after walking")
    if "True" in a["sitting"]:
        trig("sitting"); g.run("press Take","wait 2.5"); fr_("up by Take"); p=me(); g.run("axis Vertical -1 0.5","wait 0.6"); show("walks",p,me())
