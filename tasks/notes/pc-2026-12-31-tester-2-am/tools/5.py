import math
x.calm(r); P=f31.POND; near=lambda:[(h,p) for h,p in s.nearest(r,"LOD_GroupToggle",100,"Waterfall")]
g.run("tp %.2f %.2f %.2f 144"%P,"wait 5"); w=near(); show("waterfalls within 100 m of the watcher",w); a=d.here(r)
bodies=[h for h,p in s.nearest(r,"MeshRenderer",100,"Waterfall_cave  (",most=1500)]
def rd(): return [vals("get %s LOD_GroupToggle._currentVisibility"%h)[0] for h,p in w],[vals("get %s MeshRenderer.enabled"%h)[0] for h in bodies]
show("live",a,rd()); r.shot("s5-live"); m=r.mark()
T=s.known(r,FAR)["at"]["830-m"]["t"]; s.show(r,FAR); s.view(r,"FirstPerson"); g.run(*s.stand(r,T)); g.run("wait 1.5"); show("replay at the plain",rd())
one=["get %s LOD_GroupToggle._currentVisibility"%w[0][0],"get %s MeshRenderer.enabled"%bodies[0],"get static:UnityEngine.Time realtimeSinceStartup","get player Transform.position","wait 0.05"]
q=g.run("get static:UnityEngine.Time realtimeSinceStartup","call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),*(one*50),timeout=90)
t0=float(s.value(q[0]).split()[0]); last=None; q=[c for c in q[2:] if c.cmd.startswith("get")]
for i in range(0,len(q),4):
    v=(s.value(q[i]),s.value(q[i+1]))
    if v!=last: show("  after ESC %.2f s"%(float(s.value(q[i+2]).split()[0])-t0),v,s.value(q[i+3])); last=v
x.leave(r); time.sleep(3); show("5 s after",rd(),d.here(r),"moved",round(e2e.dist(a,d.here(r)),2)); r.shot("s5-after"); show("can walk m",x.free(r)); show(errs(m)); r.unwind()
