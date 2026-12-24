from z import *
I_="call static:TheForest.Utils.LocalPlayer Inventory."; H="call static:Hq5 "
FX,FZ,EX,EZ=580.0,943.78,572.24,951.55
def state(n):
    R(H+"State %s/%s.st"%(O,n)); d={}
    for l in open(O+"/%s.st"%n).read().splitlines(): p=l.split("|"); d[p[0]]=p[1:]
    return d
def own(d): return {k.split(" #")[0]:v[:4] for k,v in d.items() if k.startswith(("fire 5","food 5","effigy 5","fire","food","effigy"))}
if __name__=="__main__" and "cap" in A0:
    R("tp 590 %.1f 946 284"%(gy(590,946)+2.4),"wait 1.5",I_+"AddItem 123 3 true false null","wait .3")
    R(I_+"RemoveItem 87 1 true false"); print("axes",z(I_+"AmountOf 87 false",show=False)); dll(); h=near1("Fire2","",30); print(h); R("call %s Fire2.Action_LightFire"%h,"wait 1","call %s Fire2.set_Fuel 100"%h)
    z(H+"Steak %s %s 0 1"%(FX,FZ),H+"Light %s %s"%(EX,EZ),"wait 1"); bag(tag="bag"); print(own(state("s3a")))
    p=pos(); spot("zzs","%.2f %.2f %.2f 284 0"%p,"%.2f %.2f %.2f 3 60 3"%p,"633.6 92 -681.4 .5 60 6"); capstart("zzs"); print(R("status")[0].lines[:3])
if __name__=="__main__" and "rec" in A0:
    IV="static:LocalPlayer"; m=mark(); R("restart zzs","waitidle 30","wait 1","tab close",timeout=60); print("start",pos(),own(state("s3s"))); R("shot r0")
    go(560,955,8); time.sleep(1.0); print(str(g(M+"._timer.Status")))
    R(I_+"RemoveItem 87 1 true false","wait .2"); print("axes",z(I_+"AmountOf 87 false",show=False))
    R(*["call %s Inventory.AddItem %s true true null"%(IV,a) for a in ("57 2","53 2","54 1")],"press Inventory 5","wait 1.5",*["call %s Inventory._craftingCog.Add %s 1 null"%(IV,i) for i in (57,53,54)],"wait .5","call %s Inventory._craftingCog.DoCraft"%IV,"wait 1.2","shot r1","press Inventory 5","wait 1.5")
    R("tp 650 %.1f -690 300"%(gy(650,-690)+2.4),"wait 5"); print(pos()); go(642,-685,6); time.sleep(2); go(635.3,-681.4,3); time.sleep(3); t1=rt(); time.sleep(2.5); R("shot r2","wait 2.5"); print("in the bush",t1,rt(),pos())
    go(633.6,-681.4,3); time.sleep(1.5); print(pos()); since(m,"finished|aborted|xception|start state|rafted"); shot("r0","r1","r2"); sheet(["r0","r1","r2"],"rs.jpg",900,2)
