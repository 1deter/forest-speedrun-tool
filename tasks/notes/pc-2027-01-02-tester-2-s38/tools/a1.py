# T-1589: cross and bonfire put up in the run, a wall of before it; all hit by a real axe; WATCH; the save loaded through the title; WATCH again
r.step="s38a1"; BB.clean(r); AT={}; SID="e2e-s38-axe"
def ready(r): AT["wall"]=up("Wall",618,-711); return M.to_start(r)
def build(k,kind,x):
    def act(r,out):
        AT[k]=up(kind,x,-711)
        if k=="fire" and AT[k]: show("lit",b.light(r,*AT[k]),b.lit(r,*AT[k]))
        g.run(*b.look_at(*AT[k],back=4),"wait .5"); b.seen(k,*AT[k],7)(r,out)
    return act
def old(r,out): g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1",*b.look_at(*AT["wall"],back=4),"wait .5",errors_ok=True); b.seen("wall",*AT["wall"],7)(r,out)
def hit(k,want=2,most=10):
    def act(r,out):
        a=AT[k]; last=k; got=0
        for j in range(most):
            g.run(P_("Stand",a[0],a[1]-(1.6,1.3,1.1)[j%3],0),"wait .5",*S.tilt(30 if k=="fire" else 15),"press Fire1","wait 1.3",errors_ok=True); q="%s-s%d"%(k,j); b.drawn(r,"run-"+q,*a,7)
            if b.changed(r,last,q): got+=1; last=q
            if got>=want: break
        g.run(*b.look_at(*a,back=4),"wait .5"); b.seen(k+"-hit",*a,7)(r,out); show(k,"strokes",j+1,"that changed it",got,"meshes changed",b.changed(r,k,k+"-hit"),"health",[g.run("get %s BuildingHealth.Hp"%h[0],errors_ok=True)[0].lines for h in b.of(r,"BuildingHealth",*a,5)][:2])
    return act
out=S.film(r,SID,[(1.5,build("cross","Cross",636),None),(0,build("fire","BonFire",654),None),(0,old,None),(0,hit("cross"),None),(0,hit("fire"),None),(0,hit("wall"),None),(0,("wait .5",),"end")],state={"hands":True,"prepare":ready})
NN=("cross","fire","wall","cross-hit","fire-hit","wall-hit"); mk=S.show(r,SID); b.same(r,out,NN,"cross and bonfire of the run, wall of before, hit by the axe"); S.beside(r,out,NN,"one building each, crooked from the blow on",crop=None); S.over(r,mk); show(errs(mk)[:4])
import pickle; pickle.dump({"out":{k:v for k,v in out.items() if k in("at","lists","place")},"AT":AT},open("C:/ForestCopies/s38-a1.pkl","wb")); show([p.name for p in r.folder.glob("*beside*")][-3:],r.folder)
