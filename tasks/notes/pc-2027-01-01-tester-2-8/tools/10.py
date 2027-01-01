# T-2858 5 (wanted): burning before the run, put out in it; RecordBuildings off, the watcher's own fire there out
r.step="10"; A=(625.0,-702.0); RB="%s %s._recordBuildings"%(e2e.PLUGIN,g.mod("runtimer")); was=g.get(*RB.split(" ",1)); show("RecordBuildings",was)
g.run("set %s false"%RB); r.undo("set %s %s"%(RB,was.lower())); got=None
for k in range(1,4):
    sid="e2e-58-out%d"%k; BB.clean(r)
    def ready(r): BB.must(r,"Fire",*A); BB.light(r,*A); g.run("wait 1.5"); return M.to_start(r)
    def out_(r,o): o["t0"]=S.number(g.run(S.elapsed(r))[0]); show("off",g.run("call %s Fire2.Off"%BB.of(r,"Fire2",*A)[0][0],"wait 1",errors_ok=True)[0].error)
    S.film(r,sid,[(1.5,lambda r,o:g.run(*BB.look_at(A[0],A[1]-2.1,back=2.2),*S.tilt(35),"wait 0.5"),None),(0,see("u1",A,sid),None),(0,("wait %.3f"%(0.2+0.37*k),),None),(0,out_,None),(0,see("out",A,sid),None)],state={"hands":True,"prepare":ready})
    p_=pair(sid); show(sid,S.known(r,sid).get("t0"),p_)
    if any(len(q[1])>1 and q[1][0].split("|")[2]==q[1][1].split("|")[2] for q in p_): got=sid; break
if got:
    o=S.known(r,got); show("own lit",BB.lit(r,A[0],A[1]-2.1)); mk=S.show(r,got); S.view(r,"FirstPerson"); t=o["t0"]; look(A,got,(("start",0.05),("u1",o["lists"]["u1"]["t"]),("before",t-0.1),("out",o["lists"]["out"]["t"])),("u1","out")); S.over(r,mk)
g.run("set %s %s"%(RB,was.lower())); show("put back",g.get(*RB.split(" ",1)))
