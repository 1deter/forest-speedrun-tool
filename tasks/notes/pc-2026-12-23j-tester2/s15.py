from s7 import *
# 15: what hangs on racks, garden, cabin and gate hit; 16: five stones
LP="static:TheForest.Utils.LocalPlayer Inventory."
K=["WeaponRack","ArmorMannequin","SnackHolder","DryingRackLite","Garden","WallDefensiveGate","SkinRack"]
if __name__=="__main__":
    with Session("s15",K) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in K: del T.plots[k]
        T.spot(); R=Rec(S,None)
        R.do(*["call %sAddItem %d 5 true false null"%(LP,i) for i in (79,123,142,103,207,205,230,204,44,114,50)])
        R.begin()
        def stand(x,z,yaw,*l): return R.do(probe("Stand",x,z,yaw),"wait .5",*l)
        # bow on the rack: from both sides, until something hangs
        x,z,w=make(R,"WeaponRack"); stand(x,z-6,0); R.look("rack0",x,z,6)
        sl=near("WeaponRackSlot",x,z,6); print("slots",len(sl)); hung=0
        for h,p in sl[:6]:
            for side in(-.9,.9):
                r=R.do(probe("Stand",p[0],p[2]+side,0 if side<0 else 180),"wait .4","set %s WeaponRackSlot._currentAddItem %d"%(h,79 if hung==0 else 80),"wait .15","press Craft","wait .7","get %s WeaponRackSlot._storedItemGO"%h,quiet=True)
                v=" ".join(r[-1].lines) if not r[-1].error else r[-1].error
                if "null" not in v.lower() and not r[-1].error: hung+=1; print("   hung",v[:100]); break
            if hung==2: break
        stand(x,z-5,0); R.look("rack1",x,z,6,after=.4)
        # armour and food
        for n,kind in(("ArmorMannequin","MultiItemRack"),("SnackHolder","MultiItemRack")):
            x,z,w=make(R,n); stand(x,z-4,0); R.look(n+"0",x,z,5); h=near(kind,x,z,5); print(n,h)
            for h_,p in h[:1]:
                R.do(probe("Stand",x,z-1.3,0),"wait .6")
                for k in(0,1,2,3): R.do("set %s MultiItemRack.CurrentSlot %d"%(h_,k),"wait .1","press Craft","wait .5",quiet=True)
                print("  ids",[R.do("get %s MultiItemRack._storedItemIds[%d]"%(h_,k),quiet=True)[0].lines for k in range(4)])
            stand(x,z-4,0); R.look(n+"1",x,z,5,after=.4)
        x,z,w=make(R,"DryingRackLite"); stand(x,z-5,0); R.look("dry0",x,z,6); R.do(probe("Stand",x,z-1.4,0),"wait .6","press Craft","wait .7"); stand(x,z-5,0); R.look("dry1",x,z,6,after=.4); print("cook",near("Cook",x,z,6))
        x,z,w=make(R,"Garden"); stand(x,z-7,0); R.look("garden0",x,z,7); g=near("Garden",x,z,7); R.do(probe("Stand",x,z-2,0),"wait .6","press Craft","wait .7","press Rotate","wait .2","press Craft","wait .7"); stand(x,z-7,0); R.look("garden1",x,z,7,after=.4); print("dirt",near("GardenDirtPile",x,z,7))
        x,z,w=make(R,"WallDefensiveGate"); stand(x,z-7,0,"wait 1"); R.look("gate0",x,z,9)
        for i in(1,2,3): R.do(probe("Use",x,z,9,R.f/("gate%d.log"%i))); R.look("gatehit%d"%i,x,z,9,after=.3)
        R.finish(); R.replay(); R.sheet(); T.stop(); print(S.f)
