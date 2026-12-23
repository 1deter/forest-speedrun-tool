"""step 15, the rest: a bow on the rack, food in the holder"""
from s15 import *
if __name__=="__main__":
    K=["WeaponRack","SnackHolder"]
    with Session("s15d",K) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in K: del T.plots[k]
        T.spot(); R=Rec(S,None); R.do(*["call %sAddItem %d 5 true false null"%(LP,i) for i in (79,123,103,207,205,230,204,44,114)])
        R.begin(); val=lambda *l:[" ".join(b.lines or [str(b.error)])[-60:] for b in R.do(*l,quiet=True)]
        x,z,w=make(R,"WeaponRack"); sl=sorted(near("WeaponRackSlot",x,z,7),key=lambda a:a[1][0]); h,p=sl[0]
        R.do("tp %.2f %.2f %.2f 0"%(p[0],p[1]+.5,p[2]-1.2),"wait .6"); R.do("set %s WeaponRackSlot._currentAddItem 50"%h,"wait .15")
        print("  rack",val("press Craft 3","wait .8","get %s WeaponRackSlot._storedItemGO"%h)[-1]); R.do("tp %.2f %.2f %.2f 0"%(p[0],p[1]+.7,p[2]-2),"wait .5"); R.look("bow",x,z-3.8,4,after=.3)
        x,z,w=make(R,"SnackHolder"); h,p=near("MultiItemRack",x,z,6)[0]; R.do(probe("Stand",x,z-4,0),"wait .6"); R.look("food0",p[0],p[2],4)
        got=0
        for d in(4,3.4,2.8,4.6,2.2,5.2):
            for c in("press Craft","press Craft 3"):
                R.do(probe("Stand",x,z-d,0),"wait .5"); cs=val("get %s MultiItemRack.CurrentSlot"%h)[0]; n=int(re.findall(r"= (-?\d+)",cs)[-1]) % 10
                for k in(n,0):
                    v=val("set %s MultiItemRack.CurrentSlot %d"%(h,k),"wait .1",c,"wait .6","get %s MultiItemRack._storedItemIds[%d]"%(h,k))[-1]
                    if "= 0 " not in v: got+=1; print("   in",d,c,k,v)
                if got>1: break
            if got>1: break
        R.do(probe("Stand",x,z-4,0),"wait .5")
        print("  food",[re.findall(r"= (-?\d+)",v)[-1] for v in val(*["get %s MultiItemRack._storedItemIds[%d]"%(h,k) for k in range(10)])]); R.look("food1",p[0],p[2],4,after=.4)
        R.finish(); R.replay(); R.sheet(); T.stop(); print(S.f)
        for a in sorted(S.f.glob("*.run.txt")):
            A_,B_=[ab.things((S.f/(a.name.replace("run",w))).read_text(encoding="utf-8")) for w in("run","rep")]
            for q_ in A_:
                if q_.mesh=="Aloe" or "eed" in q_.mesh or "ow" in q_.mesh: print("   has",a.name[:-8],q_.sort,q_.mesh,q_.root[:20],[round(v,2) for v in q_.p],[round(v,3) for v in q_.s])
            for what,q_,d in ab.differences(A_,B_): print("   ",a.name[:-8],what,q_.sort,q_.mesh,q_.mats[:30],q_.root[:40],str(d)[:70])
