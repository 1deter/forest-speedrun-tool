# the same with the fire in the picture (8 looked over it): he stands 1.6 m off and looks 45 degrees down; a new start of the game, a fire the game built, nobody ever burnt; not lit, then lit in the run
r.step="9"; BB.clean(r); A=(640.0,-702.0)
def flames(p): return [(l[1][:22],l[3][:20],l[-1].strip()[:26]) for l in (q.split("|") for q in open(str(p),encoding="utf-8")) if len(l)>4 and re.search("fire|flame|smoke|ember|spark",q_:="|".join(l),re.I)]
def see(n):
    def act(r,out):
        S.moment(r,out,n); to=r.folder/("run-%s.txt"%n); q=g.run(S.elapsed(r),BB.probe("Drawn",*A,12,to)); out.setdefault("lists",{})[n]={"t":S.number(q[0]),"at":A+(12,)}
    return act
def ready(r): BB.must(r,"Fire",*A); return M.to_start(r)
def light(r,out): out["lit"]=BB.light(r,*A); g.run("wait 1.5")
acts=[(1.5,lambda r,out:g.run(*BB.look_at(*A,back=1.6),*S.tilt(45),"wait 0.8"),None),(0,see("u1"),None),(4,see("u2"),None),(6.5,see("u3"),None),(9,light,None),(0,see("lit"),None),(0,("wait 0.5",),"end")]
out=S.film(r,"e2e-547-flames2",acts,state={"hands":True,"prepare":ready}); show("lit",out.get("lit"),{k:round(v["t"],2) for k,v in out["lists"].items()})
def watch(tag,sid="e2e-547-flames2"):
    mk=S.show(r,sid); S.view(r,"FirstPerson")
    for n in ("u1","u2","u3","lit"):
        L_=out["lists"][n]; to=r.folder/("%s-%s.txt"%(tag,n)); g.run(*S.stand(r,L_["t"]),BB.probe("Drawn",*A,12,to)); show(tag,n,"run",flames(r.folder/("run-%s.txt"%n))[:5],"| replay",flames(to)[:5])
    S.beside(r,out,("u1","u2","u3","lit"),"no flame before it is lit",tag=tag); S.over(r,mk)
watch("w1"); BB.smash(r,*A); g.run("wait 6"); show("own fire now",BB.lit(r,*A)); watch("w2")
