# the real crane: on its platform on foot, the real Take, up, down, then RESTART, Quick load
c=S.nearest(r,"CraneTrigger",80)
c=[h for h,_ in c if "True" in ln("get %s CraneTrigger._driveOnPlatform"%h)[0]] or [c[0][0]]; c=c[0]
clock.make_state(r,"e2e-s32-cr",(650.0,LAND[1],-700.0),hands=True,start="manual")
c=([h for h,_ in S.nearest(r,"CraneTrigger",80) if "True" in ln("get %s CraneTrigger._driveOnPlatform"%h)[0]] or [None])[0]; show("trigger",c,[ln("get %s CraneTrigger._driveOnPlatform"%h) for h,_ in S.nearest(r,"CraneTrigger",80)])
def cs(t):
    q=ln(*["get %s CraneTrigger.%s"%(c,f) for f in ("_state","_floor.enabled","_platformTr.position.y","transform.position")]); show(t,"he",me(),[v.split("=",1)[-1].strip()[:30] for v in q]); 
if not c: c=S.nearest(r,"CraneTrigger",80)[0][0]
p_=[float(v) for v in S.PLACE.search(ln("get %s CraneTrigger.transform.position"%c)[0]).groups()]; cs("before")
g.run("tp %.2f %.2f %.2f 0"%(636.05,p_[1]+.8,-702.9),"wait 1.5",*S.tilt(5)); cs("on the platform"); r.shot("g2-0")
K(0x12); g.run("wait .6"); cs("E"); r.shot("g2-1"); g.run("axis Vertical 1 3","wait 3.1"); cs("W 3 s"); r.shot("g2-2"); g.run("axis Vertical -1 2","wait 2.1"); cs("S 2 s"); r.shot("g2-3"); sheet4("g2",["g2-%d"%i for i in range(4)])
