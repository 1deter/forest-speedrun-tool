# step 3, the end: the logs in one by one by the blueprint's own AddIngredient, then walked over
hs=[v.split()[0] for v in (l.strip() for l in g.run("find Ghost_Ex_Bridge",errors_ok=True)[0].lines) if v.startswith("#")]; show("init",[(h,ln("get %s BridgeArchitect._initialized"%h)) for h in hs])
h_=[h for h in ghosts(40)]; show(h_)
for k_ in range(4): show(k_,ln("call %s Craft_Structure.AddIngredient 0"%h_[0][0],"wait 0.6")[0][-80:])
g.run("wait 1"); show("left",ghosts(40)); g.run(P_("Stand",648,-752,0),"wait 0.6",*S.tilt(-8)); r.shot("t3-c")
g.run("tp 641.3 109.0 -738.2 90","wait 1"); p_=me(); g.run("axis Vertical 1 1.2","wait 0.7"); mid=me(); r.shot("t3-d"); g.run("wait 1"); show("walk",p_,"mid",mid,"end",me())
grid("t3",["t3-a","t3-b1","t3-b2","t3-c","t3-d"],box=(.1,.05,.9,.9),cols=3)
