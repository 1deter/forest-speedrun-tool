"""bomb.py <item> <how> <delay...>: bomb, restart by <how> (r|go|kept|air), layer 2 from 0 to 0.6 s, a second restart, a swing"""
import sys,re,os
import quick as q
from stag import LP
from mk import mk
IT={"spear":None,"axe":80,"stick":57}; PR="BepInEx_Manager OverlayPlugin._host._modules[practice].BridgeRestart"
K="set BepInEx_Manager OverlayPlugin._host._modules[practice]._current.KeepLoaded "
W=["get static:UnityEngine.Time time","call %s Animator.GetLayerWeight 2"%LP]; X="call %s Stats.Explosion 5"%LP
item,how=sys.argv[1:3]; f="SPOT_"+item
if item=="spear": s=open("BASE").read()
elif os.path.exists(f): s=open(f).read()
else:
    s=mk("st-"+item,["wait .3","call %s Inventory.Equip %d false"%(LP,IT[item]),"wait 2.5"],open("BASE").read()); open(f,"w").write(s)
r=["go "+s] if how=="go" else ["call %s %s"%(PR,s)]
if how=="kept": q.bridge(["restart "+s,"wait 1",K+"true","restart "+s,"wait 1"])
out=open("../notes/bomb-new.txt","a",encoding="utf-8")
def wt(t):
    a=[]; T=None
    for c,l in q.blocks(t):
        if c==W[0]: T=q.num(l); 
        elif c==W[1]: a.append((T,float(re.search(r"([\d.]+)(?:\s+\(|\s*$)",re.sub(r".*returned","",l[0])).group(1))))
    return a
S=[x for i in range(9) for x in W+["wait 0.03"]]
for d in sys.argv[3:]:
    n="b-%s-%s-%s"%(item,how,d.replace(".","")); p=os.path.getsize(q.LOG)
    pre=["restart "+s,"wait 0.6","shot %s-0"%n]+(["tp 428 86 -4","wait .3"] if how=="air" else [])
    t=q.bridge(pre+[X,"wait "+d]+W[:1]+r+S+["shot %s-1"%n]+["wait 0.4"]+W+["echo SECOND"]+W[:1]+r+S+["shot %s-2"%n,"get player Transform.position","get %s FpCharacter.walkSpeed"%LP,"get %s MainRotator.rotationSpeed"%LP,"press Fire1 5","wait 0.3","shot %s-3"%n,"wait 1.2"]+W+["shot %s-4"%n,"anim"])
    a,b=re.split(r"(?m)^SECOND",t,maxsplit=1); L=[]
    for z in(a,b):
        w=wt(z); t0=q.num([re.search(r"(?m)^time = .*$",z).group(0)]) ; L.append(" ".join("%.2f:%.2f"%(x-t0,y) for x,y in w))
    say="== %s %s bomb %s s\n  restart 1 L2 %s\n  restart 2 L2 %s\n  %s | %s"%(item,how,d,L[0],L[1]," ".join(re.findall(r"(?m)^\S+ = (\([^)]*\)|\S+)",b)[-4:]),[x[:150] for x in b.splitlines() if x.startswith(("L1","L2"))])
    e=[x[x.find("knockback")-5:][:150] for x in q.log_since(p).splitlines() if "knockback" in x or "hit reaction" in x or "Exception" in x]
    say+="\n  log %s"%e[:2]; print(say); out.write(say+"\n")
if how=="kept": q.bridge([K+"false"])
