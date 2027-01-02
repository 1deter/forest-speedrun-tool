# T-1589: a lit fire and a weapon rack of before the run, each hit; a weapon hung, the rack hit again; WATCH; then the save loaded anew and WATCH again
r.step="s37b1"; BB.clean(r); R36=r.shared("36_building_run"); AT={}; SID="e2e-s37-hit"
def ready(r):
    r.racks_before={h for h,_ in b.of(r,"WeaponRackSlot",654,-711,30)}
    AT["fire"]=up("Fire",636,-711); AT["rack"]=up("WeaponRack",654,-711); show("lit",b.light(r,*AT["fire"]),b.lit(r,*AT["fire"])); return M.to_start(r)
def hit(k,name,base,n=5,backs=(1.3,1.0,1.7)):
    def act(r,out):
        a=AT[k]
        for j in range(n):
            g.run(P_("Stand",a[0],a[1]-backs[j%3],0),"wait .5",*S.tilt(35 if k=="fire" else 15),"press Fire1","wait 1.3",errors_ok=True); b.drawn(r,"run-"+name,*a,5)
            if b.changed(r,base,name): break
        how="axe, stroke %d"%(j+1)
        if not b.changed(r,base,name):
            how="the script's hit"
            for j in range(8):
                g.run(b.ALL.probe("Use",*a,5,r.folder/"use.log"),"wait .7",errors_ok=True); b.drawn(r,"run-"+name,*a,5)
                if b.changed(r,base,name): break
        show(name,how,"changed",b.changed(r,base,name),"health",[g.run("get %s BuildingHealth.Hp"%h[0],errors_ok=True)[0].lines for h in b.of(r,"BuildingHealth",*a,5)][:2]); g.run(*b.look_at(*a,back=4),"wait .5"); b.seen(name,*a,5)(r,out)
    return act
def lk(k,name): return lambda r,out:(g.run(*b.look_at(*AT[k],back=4),"wait .5"),b.seen(name,*AT[k],5)(r,out))
def hang(r,out):
    at=AT["rack"]; g.run(S.add(87,2),errors_ok=True); was=R36.holds(r,"WeaponRack",at)
    for lines in R36.tries(r,"WeaponRack",at,87):
        g.run(*lines,errors_ok=True)
        if R36.holds(r,"WeaponRack",at)!=was: break
    show("rack holds",was,"->",R36.holds(r,"WeaponRack",at)); g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1",errors_ok=True)
out=S.film(r,SID,[(1.5,lk("fire","fire-whole"),None),(0,hit("fire","fire-hit","fire-whole"),None),(0,lk("rack","rack-whole"),None),(0,hit("rack","rack-hit","rack-whole"),None),(0,hang,None),(0,lk("rack","rack-hung"),None),(0,hit("rack","rack-hit2","rack-hung"),None),(0,("wait .5",),"end")],state={"hands":True,"prepare":ready})
NN=("fire-whole","fire-hit","rack-whole","rack-hit","rack-hung","rack-hit2"); mk=S.show(r,SID); b.same(r,out,NN,"a lit fire hit, a weapon rack hit, hung, hit"); S.beside(r,out,NN,"one building each, hurt from each blow on; the fire burns",crop=None); S.over(r,mk)
import pickle; pickle.dump({"out":{k:v for k,v in out.items() if k in("at","lists","place")},"AT":AT},open("C:/ForestCopies/s37-b1.pkl","wb")); show("after",b.lit(r,*AT["fire"]),errs(mk)[:4],[p.name for p in r.folder.glob("*beside*")][-3:],r.folder)
