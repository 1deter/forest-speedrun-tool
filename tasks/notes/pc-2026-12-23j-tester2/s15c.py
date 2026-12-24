"""step 15, the rest: a bow on the rack, food in the holder, a plant that grows during the run"""
from s15 import *
if __name__=="__main__":
    K=["WeaponRack","SnackHolder","Garden"]
    with Session("s15c",K) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in K: del T.plots[k]
        T.spot(); R=Rec(S,None); R.do(*["call %sAddItem %d 5 true false null"%(LP,i) for i in (79,123,103,207,205,230,204,44,114)])
        R.begin(); val=lambda *l:[" ".join(b.lines or [str(b.error)])[-60:] for b in R.do(*l,quiet=True)]
        gx,gz,w=make(R,"Garden"); R.do(probe("Stand",gx,gz-4,0),"wait .4",'axis "Mouse Y" -1 .13',"wait .6","press Craft 3","wait .8",probe("Stand",gx,gz-1.6,0),"wait .4",'axis "Mouse Y" -1 .13',"wait .6","press Craft 3","wait .8"); R.look("plant0",gx,gz-1,5)
        x,z,w=make(R,"WeaponRack"); sl=sorted(near("WeaponRackSlot",x,z,7),key=lambda a:a[1][0]); h,p=sl[0]
        R.do("tp %.2f %.2f %.2f 0"%(p[0],p[1]+.5,p[2]-1.2),"wait .6"); seen=[]
        for i in range(14):
            v=val("get %s WeaponRackSlot._currentAddItem"%h)[0]; seen.append(re.findall(r"= (-?\d+)",v))
            if "= 79 " in v: break
            R.do("press Rotate 3","wait .3")
        print("  offered",seen); print("  rack",val("press Craft 3","wait .8","get %s WeaponRackSlot._storedItemGO"%h)[-1]); R.do("tp %.2f %.2f %.2f 0"%(p[0],p[1]+.7,p[2]-2),"wait .5"); R.look("bow",x,z-3.8,4,after=.3)
        x,z,w=make(R,"SnackHolder"); h,p=near("MultiItemRack",x,z,6)[0]; R.do(probe("Stand",x,z-4,0),"wait .6"); R.look("food0",p[0],p[2],4)
        for k in(0,1,2): R.do(probe("Stand",x,z-4,0),"wait .5","set %s MultiItemRack.CurrentSlot %d"%(h,k),"wait .1","press Craft","wait .6")
        print("  food",[re.findall(r"= (-?\d+)",v)[-1] for v in val(*["get %s MultiItemRack._storedItemIds[%d]"%(h,k) for k in range(10)])]); R.look("food1",p[0],p[2],4,after=.4)
        R.do(probe("Stand",gx,gz-4,0),"wait 14",'axis "Mouse Y" -1 .13',"wait .6",timeout=90); R.look("plant1",gx,gz-1,5); R.do("wait 8",timeout=60); R.look("plant2",gx,gz-1,5)
        R.finish(); R.replay(); R.sheet(); T.stop(); print(S.f)
        for a in sorted(S.f.glob("*.run.txt")):
            A_,B_=[ab.things((S.f/(a.name.replace("run",w))).read_text(encoding="utf-8")) for w in("run","rep")]
            for q_ in A_:
                if q_.mesh=="Aloe" or "eed" in q_.mesh or "ow" in q_.mesh: print("   has",a.name[:-8],q_.sort,q_.mesh,q_.root[:20],[round(v,2) for v in q_.p],[round(v,3) for v in q_.s])
            for what,q_,d in ab.differences(A_,B_): print("   ",a.name[:-8],what,q_.sort,q_.mesh,q_.mats[:30],q_.root[:40],str(d)[:70])
