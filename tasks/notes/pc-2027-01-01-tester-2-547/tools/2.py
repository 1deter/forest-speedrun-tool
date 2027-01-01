# T-2857 step 2: a log cabin and its walls broken by Collapse, RecordBuildings off; what is drawn is listed in the run and the replay just after the break
r.step="2"; BB.clean(r); W=(636.0,-711.0)
def ready(r): BB.must(r,"LogCabin",*W); return M.to_start(r)
lst=lambda n: BB.seen(n,*W,12,picture=False)
acts=[(1.5,lambda r,out:g.run(*BB.look_at(*W,back=9)),None),(0,BB.seen("stands",*W,12),None),
 (0,lambda r,out:out.__setitem__("b",BB.smash(r,*W,within=9)),None),(0,lst("fly0"),None),(0,lst("fly1"),None),(0,("wait 0.01",),"fly2"),(0,("wait 0.5",),"fly3"),(0,("wait 6",),"gone")]
r.set("runtimer","_recordBuildings","false")
try: out=S.film(r,"e2e-547-wall",acts,state={"hands":True,"prepare":ready})
finally: r.set("runtimer","_recordBuildings","true")
show("broken",out.get("b"),{k:round(v["t"],2) for k,v in out["lists"].items()},[(n,round(a["t"],2)) for n,a in out["at"].items()])
mk=S.show(r,"e2e-547-wall"); S.view(r,"FirstPerson")
import collections
fly=lambda t: collections.Counter((x.root[:28],x.path.split("/")[-1][:22]) for x in t if "ForestOverlay" in x.root or "ForestOverlay" in x.path or "Cube" in str(x))
for n in ("fly0","fly1"):
    L_=out["lists"][n]; g.run(*S.stand(r,L_["t"])); show(n,r.shot("list-"+n)); q=BB.drawn(r,"rep-"+n,*L_["at"]) or []; u=BB.of_run(r,n) or []
    names=lambda t: collections.Counter(str(getattr(x,"mesh",""))[:24] for x in t)
    a,b_=names(u),names(q); show(n,"run",len(u),"replay",len(q),"only/more run",dict(a-b_),"| only/more replay",dict(b_-a),"| Cube run",a.get("Cube"),"replay",b_.get("Cube"))
S.beside(r,out,("stands","fly2","fly3","gone"),"the cabin breaks",tag="wall"); S.over(r,mk); show(errs(mk))
