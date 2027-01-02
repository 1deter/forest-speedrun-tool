# T-1258: geese looked AT from the shore in a run, then the replay at the same clock
import math
def gees():
    at=nums(g.run("get player transform.position")[0]); eye=(at[0],at[1]+1.6,at[2]); o=[]
    for l in g.run("find gooseGo 400",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and "Actor" not in l and "[inactive]" not in l:
            p_=tuple(float(v) for v in a.groups()); o.append((math.dist(p_,eye),p_))
    return at,eye,sorted(o)
def aimg(r,out):
    g.run("tp 642 62 402.7 90","wait 1.5")
    for n in range(3):
        at,eye,o=gees(); near=[v for v in o if v[0]<40]; out.setdefault("geese",[]).append([round(v[0]) for v in o][:8])
        t=(near or o)[0]; yaw=math.degrees(math.atan2(t[1][0]-eye[0],t[1][2]-eye[2]))%360; pitch=-math.degrees(math.asin((t[1][1]-eye[1])/t[0]))
        g.run("tp %.2f %.2f %.2f %d"%(at[0],at[1]+.05,at[2],round(yaw)),*S.tilt(round(pitch)),"wait 0.3"); S.moment(r,out,"goose-%d"%(n+1)); g.run("wait 3")
SID="e2e-s22-geese%d"%(globals().get("GN",0)+1); GN=globals().get("GN",0)+1
og=S.film(r,SID,[(1.0,aimg,None),(0,("wait 0.5",),"end")],state={"hands":True}); show(og["geese"],{k:round(v["t"],1) for k,v in og["at"].items()})
mk=S.show(r,SID); S.view(r,"FirstPerson")
for n in ("goose-1","goose-2","goose-3"):
    g.run(*S.stand(r,og["at"][n]["t"])); r.shot("rep-"+n); show(n,m39.copies(r))
x.leave(r); show(errs(mk))
W_,H_=Image.open(r.folder/"rep-goose-1.png").size; bx=(int(W_*.3),int(H_*.3),int(W_*.7),int(H_*.7)); pr=[]
for n in ("1","2","3"):
    for k in ("run-","rep-"): small(k+"goose-"+n,"g"+k+n,bx,700); Image.open("C:/ForestCopies/s22-g%s%s.jpg"%(k,n)).save(r.folder/("g"+k+n+".jpg")); pr.append("g"+k+n)
sheet("geese",pr,2); Image.open(r.folder/"geese.jpg").save("C:/ForestCopies/s22-geese.jpg")
