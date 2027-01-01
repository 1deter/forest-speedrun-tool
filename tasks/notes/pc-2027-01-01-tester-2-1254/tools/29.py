t0=time.time(); BB.clean(r); PS="e2e-s9-pot"; POT=(319.17,64.93,945.59)
def pots(d=6): return S.nearest(r,"PickUp",d,"Pot_1")
def pact(r,out):
    g.run(*S.before_it(POT,0.8,60),"wait 2"); n=len(pots()); S.moment(r,out,"pt-stands"); r.real("key",0,"12",1.2); g.run("wait 1"); S.moment(r,out,"pt-gone"); show("pots",n,len(pots()),"bag",S.many(r,142))
def ready(r): b("call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 142 1 false false"); show("bag",S.many(r,142)); return []
o=S.film(r,PS,[(1.5,lambda r,o:g.run("tp 322 67 946 270","wait 3"),None),(0,pact,None)],state={"hands":True,"prepare":ready})
show([l[-110:] for l in o["said"] if "world" in l],{k:round(v["t"],2) for k,v in o["at"].items()},"s",round(time.time()-t0))
