M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); x,y,z=M.SEA; SID="e2e-r38-raftload"
was,r.step=r.step,"38-7"; BB.clean(r); g.run("bag" if 0 else "wait 0.2")
b(equip(80)) if "equip" in globals() else None
def at():
    f=S.nearest(r,"RaftPush",60)
    return [(h,tuple(round(v,1) for v in map(float,S.PLACE.search("\n".join(g.run("get %s RaftPush._raft.transform.position"%h,errors_ok=True)[0].lines)).groups()))) for h,_ in f]
P_=BB.ALL.probe
g.run("tp %.0f %.0f %.0f 0"%M.SEA,"wait 1.2",P_("Make","Raft"),"wait 0.5",P_("Place"),"wait 0.3",P_("Build",x,z,24),"wait 2",errors_ok=True,timeout=60)
a=at(); show("built",a); h=a[0][0]
m_=S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)); q=[float(v) for v in m_.groups()]
g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 2"); show("before the capture",at())
g.run("capture "+SID,timeout=240); g.run("wait 1"); r.shot("38-7-captured")
g.run("call %s RaftPush.GrabEnter"%at()[0][0],"press Take 3","wait 1.5","axis Horizontal 1 1.2","hold Fire1 6","wait 6.5","press Take 3","wait 1.2",errors_ok=True,timeout=60)
show("rowed",at()); r.shot("38-7-rowed"); mk=r.mark()
g.run("restore "+SID,"wait 3",timeout=240); show("loaded",at()); r.shot("38-7-loaded")
show([l[:200] for l in r.said(mk).splitlines() if "rafts and sleds" in l or "Exception" in l or "[Error" in l]); r.step=was
