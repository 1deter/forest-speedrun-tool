"""q3.py own|gone : WATCH; own = after loading the save again (the watcher's stand)"""
from s18 import *
f=Path(open("lastq.txt").read()); tag=sys.argv[1]; pos,c,_,_=json.loads((f/"pos.json").read_text())
if tag=="own": G.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true",probe("Stand",c[0],c[1],0),"wait 2")
for a,(x,z,w) in pos.items(): print(a,"own standing",len(near("BuildingHealth",x,z,w/2+2)))
R=attach(f); 
if tag=="gone": G.run("tab close",probe("Stand",c[0],c[1],0),"wait 1","call %s %s.ToggleReplayCamera"%(P,R.S.M),"wait 2","set %s %s._camView FirstPerson"%(P,R.S.M))
else: watch(R)
R.at=[q for q in R.at if not q[0].endswith(("_1","_2","_4"))]
for q in R.at: R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,R.S.M),"set %s %s.T %.4f"%(P,R.c,q[4][0]+.004),"wait %s"%(.7 if "before" in q[0] else .3),probe("Drawn",q[1],q[2],q[3],f/("%s.%s.txt"%(q[0],tag))))
compare(R,tag); at={q[0]:q for q in R.at}
for a in ("fire","pit"):
    q=at[a+"_0"]; s=play(R,q[4][0]-3.2,q[1],q[2],q[3],6,.12,tag+a)
    for k,(cl,l) in enumerate(s): print("  %s %+.2f s: flames %d lights %d"%(a,cl-q[4][0],sum(u.sort=="particles" and "Fire" in u.mesh for u in l),sum(u.sort=="light" for u in l)))
    sheet(R,tag+a,6,cols=6,w=320)
G.run("call %s %s.ToggleReplayCamera"%(P,R.S.M),"wait 1")
