# T-1589: the save loaded anew through the title, the same run watched again, then a jump back and ESC
import pickle
r.step="s38a2"; q=pickle.load(open("C:/ForestCopies/s38-a1.pkl","rb")); out,AT=q["out"],q["AT"]; SID="e2e-s38-axe"; NN=("cross","fire","wall","cross-hit","fire-hit","wall-hit")
mk=r.mark(); e2e.to_title(r.context()); e2e.load_slot(r.context(),e2e.SLOT); g.run("wait 2"); x.calm(r)
show("standing after the load",[(k,b.of(r,"BuildingHealth",*a,5)) for k,a in AT.items()]); w0={k:b.drawn(r,"own-"+k,*a,7) for k,a in AT.items()}
mw=S.show(r,SID); b.same(r,out,NN,"the same after the save is loaded anew",tag="again"); S.beside(r,out,NN,"as before the load",crop=None,tag="again"); S.over(r,mw)
show("after ESC",[(k,[(z[0],z[1].mesh) for z in b.ALL.differences(w0[k],b.drawn(r,"own2-"+k,*a,7)) if z[0] in b.WRONG][:4]) for k,a in AT.items()],errs(mk)[:5]); show([p.name for p in r.folder.glob("*beside*")][-3:],[p.name for p in r.folder.glob("*again*")][-8:])
