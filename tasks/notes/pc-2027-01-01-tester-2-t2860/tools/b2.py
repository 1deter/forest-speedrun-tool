# the bush replay played to the run picture's moment and PAUSED, then the picture; on past the way out; T-2859.md 1, 4
SIDB="e2e-2860-bush"; o=S.known(r,SIDB); q=o["bush"][0]; TB=(q[0],q[2]); A=o["at"]; t0=A["bush-in"]["t"]-4; t=A["bush-later"]["t"]
g.run("tp %.1f %.1f %.1f 270"%(q[0]+70,q[1]+12,q[2]+70),"wait 4"); mk=S.show(r,SIDB); S.view(r,"FirstPerson"); g.run(*S.stand(r,t0),"wait 1"); show("paused at",play_to(t),"the run's",round(t,2)); r.shot("b-played"); bends("played, paused",TB); g.run("wait 2"); r.shot("b-played2")
show("paused at",play_to(A["bush-left"]["t"]-0.3)); r.shot("b-left"); bends("left behind",TB); g.run(*S.stand(r,t),"wait 1.5"); r.shot("b-jump"); bends("jumped",TB); x.leave(r); show(errs(mk)[:3])
