# T-1189's step: a run in which a feather goes on the axe half way, the bag open
t0=time.time(); ME=LP; C='call %s '%ME; COG='Inventory._craftingCog'; x=r.shared("replays"); x.leave(r); x.calm(r); sid="e2e-2875-feather"
def cnt(): 
    b_=g.run("call %s Inventory.ItemsUpgradeCounters.get_Item 80"%ME,errors_ok=True)[0]; return "none" if b_.error else " ".join(b_.lines)[:160]
def feather(r,out):
    show("before the craft",cnt())
    g.run(*S.STASH)
    q=g.run(C+'Inventory.AddItem 80 1 true false null',C+'Inventory.AddItem 42 1 true false null',C+'Inventory.AddItem 104 1 true false null','wait 0.5','press Inventory','wait 1.5',
      C+'Inventory.RemoveItem 80 1 false false',C+'Inventory.RemoveItem 42 1 false false',C+'Inventory.RemoveItem 104 1 false false',C+COG+'.Add 80 1 null',C+COG+'.Add 42 1 null',C+COG+'.Add 104 1 null','wait 0.3',
      'get %s %s._validRecipe._name'%(ME,COG),C+COG+'.DoCraft','wait 5','press Inventory','wait 1.5','get %s Inventory.CurrentView'%ME,S.equip(80),"wait 2",errors_ok=True,timeout=60)
    show("recipe",q[13].lines,"view",q[18].lines,"after",cnt()); out["crafted"]=S.number(g.run(S.elapsed(r))[0])
def ready(r): g.run(S.add(80),S.equip(80),"wait 2"); show("at the start",cnt()); return []
mk=r.mark()
out=S.film(r,sid,[(1.0,None,"bare"),(3.0,feather,"feather"),(0,("wait 2",),"later")],state={"hands":True})
show({k:v["t"] for k,v in out["at"].items()},"crafted by",out.get("crafted"),errs(mk)[:3],round(time.time()-t0)); [show(r.folder/("run-%s.png"%k)) for k in out["at"]]
