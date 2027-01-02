# FREE CAM placed by the replay's own camera, behind the wall and to the side; what the blue line is: the spot's zones
S.view(r,"Free"); show("end",F.END,F.X,F.Z,LAND); Y=93.5; PL="call %s._replayCam.Place"%RC
def at_(n,t,x_,y_,z_,pi,ya):
    g.run(*S.stand(r,t)); q=g.run("%s %.1f,%.1f,%.1f %d %d"%(PL,x_,y_,z_,pi,ya),"wait 0.4",errors_ok=True); r.shot(n); return n if not q[0].error else show(q[0].error) or n
ps=[]
for t in ("carried","blue","blue5","sticks"): ps.append(at_("fb-"+t,TA[t],660,Y+5,-702,30,180))
for t in ("carried","blue","blue5","sticks"): ps.append(at_("ff-"+t,TA[t],667,Y+4,-719,25,315))
ps.append(at_("fa-again",TA["blue5"],660,Y+5,-702,30,180)); ps.append(at_("fa-wide",TA["blue5"],660,Y+25,-735,40,0))
grid("p1f",ps,box=(.0,.0,1,1)); show("zones",[l for l in r.said(MK).splitlines() if "one" in l and "Replay" in l][-3:])
show([ln("get %s %s._selected.%s"%(e2e.PLUGIN,g.mod("practice"),q))[0] for q in ("Start","End","StartTrigger","EndTrigger","End.P","EndZone")])
