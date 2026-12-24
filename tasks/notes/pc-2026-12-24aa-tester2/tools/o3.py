from ob import *
m=t.log.mark(); w=lambda:re.search(r"= (\S+)",R("get static:ForestOverlay.Game.BuildWatch _worst")[0].lines[0]).group(1)
def show_(): print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|valid|VALID|xception",l)))
KIND=ARG[0]; X,Z=map(float,ARG[1].split(",")); CORN=[tuple(map(float,c.split(":"))) for c in ARG[2].split(",")]
R(probe("Stand",X,Z,0),"wait .7"); print(said(R(probe("Make",KIND))[0])); R("wait .8","shot i0"); n=["i0"]
for i,(dx,dz) in enumerate(CORN):
    R(probe("Stand",X+dx,Z+dz,0),"wait .7","press Fire1 8","wait .5","shot i%d"%(i+1)); n.append("i%d"%(i+1))
if len(ARG)>3: 
    for a in ARG[3].split(","): R("press %s 8"%a,"wait .8")
    R("shot i9","wait .5"); n.append("i9")
show_(); print("worst",w()); sheet(n,3,"o3.jpg")
