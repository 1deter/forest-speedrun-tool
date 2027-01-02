# T-1258 and T-2331: birds and geese each looked AT from near; the replay with and without the game's motion blur, own birds about
import math
def find_(name,at,m):
    o=[]
    for l in g.run("find %s 400"%name,errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a and "Actor" not in l and "Controller" not in l and "[inactive]" not in l:
            p_=tuple(float(v) for v in a.groups()); o.append((math.dist(p_,at),p_,l.split()[1].split("/")[-1]))
    return sorted(v for v in o if v[0]<m)
def me(): return tuple(float(v) for v in re.findall(r"-?\d+\.?\d*",S.value(g.run("get player transform.position")[0]))[:3])
def aim(word,tries,out,tag,m=60):
    n=0
    for i in range(tries):
        at=me(); eye=(at[0],at[1]+1.6,at[2]); f_=[v for v in find_(word,eye,m) if v[0]>2]
        if not f_: g.run("wait 1"); continue
        d,t,nm_=f_[0]; yaw=math.degrees(math.atan2(t[0]-eye[0],t[2]-eye[2]))%360; pitch=-math.degrees(math.asin((t[1]-eye[1])/d))
        g.run("tp %.2f %.2f %.2f %d"%(at[0],at[1]+.05,at[2],round(yaw)),*S.tilt(round(pitch)),"wait 0.25"); n+=1; S.moment(r,out,"%s-%d"%(tag,n)); out.setdefault("aimed",[]).append((tag,n,nm_,round(d,1),round(yaw),round(pitch)))
def act_b(r,out): aim("lb_",3,out,"bird")
def act_g(r,out): g.run("tp 642 66 402.7 90","wait 2"); aim("goose",3,out,"goose")
od=S.film(r,"t1258-aimed",[(1.5,act_b,None),(0,act_g,None),(0,("wait 0.5",),"end")],state={"hands":True}); show(od.get("aimed"),{k:round(v["t"],1) for k,v in od["at"].items()})
mk=S.show(r,"t1258-aimed"); S.view(r,"FirstPerson"); nn=[n for n in od["at"] if n!="end"]
for n in nn: g.run(*S.stand(r,od["at"][n]["t"])); r.shot("noblur-"+n)
show("copies",r.shared(P39).copies(r)); MB="static:TheForestQualitySettings UserSettings.MotionBlur"
r.undo("set %s None"%MB)
x.leave(r); show(errs(mk))
