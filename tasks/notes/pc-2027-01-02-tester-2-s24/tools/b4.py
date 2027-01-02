# T-1214, 1: a sled pushed about 20 m in a run by the game axis the W key feeds (the real W did not reach the game), then the replay
import threading,math
SP_=(654.0,-711.0); b=BB; b.clean(r)
def prep(r): b.must(r,"LogSled",*SP_,back=8); return ["tp %.2f %.2f %.2f 270"%(F.X,F.Y+.2,F.Z),"wait 1"]
slp=lambda:(S.nearest(r,"activateSledPush",60) or [(0,None)])[0][1]
def sled(r,out):
    h,at=b.of(r,"activateSledPush",*SP_,9)[0]
    g.run(b.ALL.probe("Stand",at[0]-1.5,at[2],90),"wait 0.8","call %s activateSledPush.enableSled"%h,"wait 1.8",errors_ok=True); S.moment(r,out,"held"); out["p0"]=slp()
    g.run("axis Vertical 1 3.6","wait 1.5"); S.moment(r,out,"pushing"); g.run("wait 2.6"); out["p1"]=slp()
    g.run("press Take","wait 1.5"); S.moment(r,out,"let-go"); g.run("axis Vertical -1 1.2","wait 1.6"); S.moment(r,out,"behind"); out["p2"]=slp()
o4_=S.film(r,"t1214-sled-m",[(1.5,sled,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":prep})
show(o4_["p0"],o4_["p1"],o4_["p2"],{k:round(v["t"],2) for k,v in o4_["at"].items()},o4_["said"][-4:])
