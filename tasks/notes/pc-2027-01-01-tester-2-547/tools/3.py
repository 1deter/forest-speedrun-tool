# T-2857 step 2 again: a finished log cabin, one wall of it broken by its own Collapse, RecordBuildings off; the clock is read in the same batch as each list
import collections
r.step="3"; BB.clean(r); W_={}
def ready(r): W_["at"]=up("LogCabin",636,-711,back=11,reach=8); return M.to_start(r)
def lst(n):
    def act(r,out):
        to=r.folder/("run-%s.txt"%n); x,z=W_["at"]; q=g.run(S.elapsed(r),BB.probe("Drawn",x,z,14,to)); out.setdefault("lists",{})[n]={"t":S.number(q[0]),"at":(x,z,14)}
    return act
def hit(r,out):
    c=BB.of(r,"BuildingHealthChunk",*W_["at"],9); out["b"]=len(c); x,z=W_["at"]
    q=g.run("call %s BuildingHealthChunk.Collapse %.2f,%.2f,%.2f"%((c[0][0],)+c[0][1]),"wait 0.05",S.elapsed(r),BB.probe("Drawn",x,z,14,r.folder/"run-fly0.txt"),"wait 0.35",S.elapsed(r),BB.probe("Drawn",x,z,14,r.folder/"run-fly1.txt"),errors_ok=True)
    show([a.error for a in q if a.error]); out.setdefault("lists",{}).update(fly0={"t":S.number(q[2]),"at":(x,z,14)},fly1={"t":S.number(q[5]),"at":(x,z,14)})
acts=[(1.5,lambda r,out:g.run(*BB.look_at(*W_["at"],back=11)),None),(0,lst("stands"),"stands"),(0,hit,"fly2"),(0,("wait 0.3",),"fly3"),(0,("wait 5",),"gone"),(0,lst("gone"),None)]
r.set("runtimer","_recordBuildings","false")
try: out=S.film(r,"e2e-547-wall2",acts,state={"hands":True,"prepare":ready})
finally: r.set("runtimer","_recordBuildings","true")
show("chunks",out.get("b"),{k:round(v["t"],2) for k,v in out["lists"].items()},[(n,round(a["t"],2)) for n,a in out["at"].items()])
mk=S.show(r,"e2e-547-wall2"); S.view(r,"FirstPerson")
def cnt(p): return collections.Counter((l[1][:18],l[3][:16],l[-1].strip()[:24]) for l in (q.split("|") for q in open(str(p),encoding="utf-8") if q.startswith("mesh")))
base=cnt(r.folder/"run-stands.txt")
for n in ("fly0","fly1","gone"):
    L_=out["lists"][n]; x,z=W_["at"]; to=r.folder/("rep-%s.txt"%n); g.run(*S.stand(r,L_["t"]),BB.probe("Drawn",x,z,14,to)); r.shot("list-"+n)
    a,c=cnt(r.folder/("run-%s.txt"%n)),cnt(to); show(n,"RUN new",dict(a-base),"| REPLAY parts",{k:v for k,v in c.items() if "Overlay_Part" in k[2]},"| Cube in replay",sum(v for k,v in c.items() if "Cube" in k[0]))
S.beside(r,out,("stands","fly2","fly3","gone"),"the wall breaks",tag="wall"); S.over(r,mk); show(errs(mk))
