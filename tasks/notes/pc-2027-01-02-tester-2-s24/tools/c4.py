# T-1214, 3: a raft from before the run (in its start state), rowed in the run; WATCH while he stands on it; ESC; rowed again
SX=(690.7,44.7,-312.2)
def prep(r):
    b.clean(r); g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2",P_("Make","Raft"),"wait 0.5",P_("Place"),"wait 0.3",P_("Build",x_,z_,24),"wait 2",errors_ok=True,timeout=60); show("raft",rafts())
    return ["tp %.2f %.2f %.2f 270"%(F.X,F.Y+.2,F.Z),"wait 1"]
def rows(r,out):
    h=seat(); S.moment(r,out,"on"); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.8"); S.moment(r,out,"oar"); out["on"]=ride(); g.run("axis Horizontal 1 1","hold Fire1 5","wait 3"); S.moment(r,out,"rowing"); g.run("wait 2.5"); out["rode"]=rafts(); S.moment(r,out,"rowed"); g.run("press Take 3","wait 1")
o3=S.film(r,"t1214-raft2",[(1.5,rows,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":prep})
show(o3["on"],o3["rode"],{k:round(v["t"],2) for k,v in o3["at"].items()},[l for l in o3["said"] if "world" in l])
