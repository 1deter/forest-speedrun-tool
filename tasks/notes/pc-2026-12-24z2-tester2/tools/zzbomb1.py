import sys; sys.argv[1:]=["b"]
from b23 import *
from br import pieces
LPc="call static:TheForest.Utils.LocalPlayer "
with Session("bomb",["LogCabinMed"]) as S:
    T=S.T; A.reach=90; T.spread(); layout(T,{"w":"LogCabinMed"}); T.spot(); R=Rec(S,None); x,z,w=650.0,-726.0,13.04; A_=re.search(r"#-?\d+",G.run("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0); G.run("set %s TheForestAtmosphere.TimeOfDay 30"%A_); c=len(near("BuildingHealthChunk",x,z,w/2+2)); hs=lambda:[h for h,p in near("BuildingHealth",x,z,3)]
    print("at",x,z,w,"parts",c,"health",hs()); r=w/2+7
    R.begin(); R.do(LPc+"Inventory.AddItem 29 2 true false null",LPc+"Inventory.Equip 29 false",probe("Stand",x,z-w/2-1.5,0),"wait 1.2"); R.do("set %s BuildingHealth._hp 150"%hs()[0]); R.look("0",x,z,r); m=t.log.mark()
    R.do(LPc+"Inventory.ThrowProjectile","wait .5",probe("Stand",x,z-40,0)); L=[]
    n=0; L=[]
    for k in range(6): L+=["wait .3",T.clock(),probe("Drawn",x,z,r,R.f/("far%d.run.txt"%k))]+["shot run_far%d"%k]
    q=R.do(*L); cl=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in q if b.cmd.startswith("get ")]; R.at+=[("far%d"%k,x,z,r,[v,v],True) for k,v in enumerate(cl)]
    R.do(probe("Stand",x,z-w/2-5,0)); R.look("near1",x,z,r,True,.25); R.look("near2",x,z,r,True,1.2); print("health after",hs(),"parts",len(near("BuildingHealthChunk",x,z,w/2+2)))
    R.finish();  print(S.f)
