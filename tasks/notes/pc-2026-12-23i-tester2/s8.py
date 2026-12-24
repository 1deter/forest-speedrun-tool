from s7 import *
LP="static:TheForest.Utils.LocalPlayer Inventory."
K=["WallDefensiveGate","WallDoorway","Wall","LogCabin","LogSled"]
if __name__=="__main__":
    with Session("s8",K) as S:
        T=S.T; T.spread()
        for k in list(T.plots):
            if k not in K: del T.plots[k]
        T.spot(); R=Rec(S,None); R.begin()
        R.do("call %sAddItem 80 1 true false null"%LP,"call %sEquip 80 false"%LP,"wait 1.5")
        x,z,w=make(R,"WallDefensiveGate"); R.do(probe("Stand",x,z-2.2,0),"wait .7"); R.look("gate0",x,z,9)
        g=near("WallDefensiveGate",x,z,10)[0][0]
        for i,(o,y) in enumerate(((-2.2,0),(2.2,180))):
            R.burst("gate%s"%"ab"[i],x,z,9,[probe("Stand",x,z+o,y),"wait .7","call %s WallDefensiveGate.GrabEnter"%g,"wait .1","press Take"],n=6)
        hit=["press Fire1","wait .35"]
        b=near("BuildingHealth",x,z,8)+near("BuildingHealthChunk",x,z,8); print("gate health",b[:2])
        for i in(1,2): R.burst("gatehit%d_"%i,x,z,9,[probe("Stand",x,z-1.7,0),"wait .8"]+hit,n=2,gap=.3)
        x,z,w=make(R,"WallDoorway"); R.do(probe("Stand",x,z-3,0),"wait .6"); R.look("door0",x,z,8); R.burst("door",x,z,8,["axis Vertical 1 1.6"],n=7,gap=.12)
        x,z,w=make(R,"Wall"); h,p=near("BuildingHealth",x,z,8)[0]; hp=["get %s BuildingHealth.HpActual"%h]
        S_=[probe("Stand",p[0]+1.5,p[2]-1.7,0),"wait .8"]; R.do(*S_); R.look("wall0",x,z,9)
        for i in(1,2): R.burst("wallhit%d_"%i,x,z,9,S_+hit,n=2,gap=.4); print("wall hp",R.do(*hp)[0].lines)
        R.do("set %s BuildingHealth.HpActual 1"%h); R.burst("fall",x,z,16,S_+hit,n=8,gap=.25); print("fell",R.do(*hp,quiet=True)[0].lines)
        R.look("fallen",x,z,16,after=5)
        x,z,w=make(R,"LogCabin"); hs=near("BuildingHealth",x,z,w/2+3); print("cabin",len(hs),hs[:2])
        # up to its front, wherever the axe finds it
        R.do(probe("Stand",x,z-w/2-3,0),"wait .6"); R.look("cabin0",x,z,w/2+3); R.do("axis Vertical 1 2.5","wait 2.7")
        for i in(1,2,3): R.burst("cabhit%d_"%i,x,z,w/2+3,hit,n=2,gap=.4); 
        if hs: print("cabin hp",R.do("get %s BuildingHealth.HpActual"%hs[0][0],"get %s BuildingHealth._maxHP"%hs[0][0])[0].lines)
        R.finish(); R.replay(); R.replay("back",-1); R.sheet(); T.stop(); print(S.f)
