"""step 15: bow and spear on a rack, armour, food, garden with plants, drying rack; hung in the run"""
from s15 import *
if __name__=="__main__":
    with Session("s15b",K) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in K or "Gate" in k or "Skin" in k: del T.plots[k]
        T.spot(); R=Rec(S,None)
        R.do(*["call %sAddItem %d 5 true false null"%(LP,i) for i in (79,123,103,207,205,230,204,44,114)])
        R.begin(); val=lambda *l:[" ".join(b.lines or [str(b.error)])[-60:] for b in R.do(*l,quiet=True)]
        x,z,w=make(R,"WeaponRack"); R.do(probe("Stand",x,z-6.6,0),"wait .5"); R.look("rack0",x,z-3.8,4)
        sl=sorted(near("WeaponRackSlot",x,z,7),key=lambda a:a[1][0])
        for h,p,it in((sl[0][0],sl[0][1],79),(sl[-1][0],sl[-1][1],None)):
            print("  rack",val("tp %.2f %.2f %.2f 0"%(p[0],p[1]+.5,p[2]-1.2),"wait .6",*(["set %s WeaponRackSlot._currentAddItem 79"%h] if it else ["press Rotate 3"]),"wait .15","press Craft 3","wait .8","get %s WeaponRackSlot._storedItemGO"%h)[-1])
        R.do(probe("Stand",x,z-6.6,0),"wait .5"); R.look("rack1",x,z-3.8,4,after=.4)
        for n,ks in(("ArmorMannequin",(0,1,2)),("SnackHolder",(0,1,2))):
            x,z,w=make(R,n); h,p=near("MultiItemRack",x,z,6)[0]; R.do(probe("Stand",x,z-4,0),"wait .6"); R.look(n+"0",p[0],p[2],4)
            for k in ks: R.do(probe("Stand",x,z-(4 if n[0]=="A" else 3),0),"wait .4","set %s MultiItemRack.CurrentSlot %d"%(h,k),"wait .1","press Craft 3","wait .6",quiet=True)
            print("  ",n,p,val(*["get %s MultiItemRack._storedItemIds[%d]"%(h,k) for k in range(10 if n[0]=="S" else 5)])); R.do(probe("Stand",x,z-4,0),"wait .5"); R.look(n+"1",p[0],p[2],4,after=.4)
        x,z,w=make(R,"DryingRackLite"); R.do(probe("Stand",x,z-4,0),"wait .6"); R.look("dry0",x,z-2,5)
        for d in(1.4,2.6): R.do(probe("Stand",x,z-d,0),"wait .6","press Craft 3","wait .7")
        R.do(probe("Stand",x,z-4,0),"wait .5"); R.look("dry1",x,z-2,5,after=.4); print("  food",near("Cook",x,z,6))
        x,z,w=make(R,"Garden")
        R.do(probe("Stand",x,z-4,0),"wait .5",'axis "Mouse Y" -1 .13',"wait .6"); R.look("garden0",x,z-1,5)
        for d in(4,2.2,1.6): R.do(probe("Stand",x,z-d,0),"wait .4",'axis "Mouse Y" -1 .13',"wait .6","press Craft 3","wait .8")
        R.do(probe("Stand",x,z-4,0),"wait .5",'axis "Mouse Y" -1 .13',"wait .6"); R.look("garden1",x,z-1,5,after=.4); print("  dirt",near("GardenDirtPile",x,z,7))
        R.finish(); R.replay(); R.sheet(); T.stop(); print(S.f)
        for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace"):
            if "goes without" in l or "not in this game" in l: print("LOG",l.strip()[:200])
        from s7a import ab
        for a in S.f.glob("*1.run.txt"):
            A_,B_=[ab.things((S.f/(a.name.replace("run",w))).read_text(encoding="utf-8")) for w in("run","rep")]
            for what,q_,d in ab.differences(A_,B_): print("   ",a.name[:-8],what,q_.sort,q_.mesh,q_.mats[:30],q_.root[:40],str(d)[:70])
