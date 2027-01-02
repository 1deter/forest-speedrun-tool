# can the grass be taken from the view, and the game slowed, for the picture's sake? both are the view's and the clock's, not the bird's
TE="static:UnityEngine.Terrain activeTerrain.detailObjectDistance"; TS="static:UnityEngine.Time timeScale"
show([(a.error or " ".join(a.lines))[:90] for a in g.run("get "+TE,"get static:UnityEngine.Terrain activeTerrain.name","get "+TS,errors_ok=True)])
GR=S.value(g.run("get "+TE)[0]); r.undo("set %s %s"%(TE,GR)); r.undo("set %s 1"%TS)
g.run("release all","tp 651 96 -673 90","wait 1.5"); show("stands",me()); V=me(); look(V,(660,92.7,-672)); g.run("wait 0.4"); r.shot("g-on"); g.run("set %s 0"%TE,"wait 0.5"); r.shot("g-off")
t0=time.time(); g.run("set %s 0.2"%TS); q=[S.number(g.run("get static:UnityEngine.Time time")[0])]; r.shot("g-slow"); q.append(S.number(g.run("get static:UnityEngine.Time time","get "+TS)[0])); show("slow: game seconds for a picture",q[1]-q[0],"real",time.time()-t0); g.run("set %s 1"%TS)
bsheet(["g-on","g-off"],"b4",.3)
show("birds",[(h,[round(v,1) for v in a]) for h,a in S.nearest(r,"lb_Bird",40)])
