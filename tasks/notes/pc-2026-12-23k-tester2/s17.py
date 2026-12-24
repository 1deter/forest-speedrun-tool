from br import *
WANT={"standA":"FireStand","standB":"FireStand","dead":"TrapDeadfall","spike":"TrapSpikedWall","noose":"TrapRope","sled":"LogSled"}
if __name__=="__main__":
    with Session("s17",["FireStand","TrapDeadfall","TrapSpikedWall","TrapRope","LogSled"]) as S:
        T=S.T; T.spread(); layout(T,WANT); T.spot(); R=Rec(S,None); R.begin()
        for a in ("standA","standB"):
            x,z,w=put(R,a,"FireStand"); R.do(probe("Stand",x,z-3,0),"wait .6"); R.look(a+"_0",x,z,6); f=near("Fire2",x,z,5); print(a,"fire",f[:1],"health",near("BuildingHealth",x,z,5)[:1])
            c=collapse(R,x,z,5)
            if a=="standA": R.do("call %s Fire2.Action_LightFire"%f[0][0],"wait 5"); R.look(a+"_lit",x,z,6); breakit(R,a,x,z,8,c)
            else: breakit(R,a,x,z,8,["call %s Fire2.Action_LightFire"%f[0][0]]+c)
            print("  gone",gone(R,x,z,5))
        for a in ("dead","spike","noose"):
            if a not in T.plots: continue
            x,z,w=put(R,a,WANT[a]); R.do(probe("Stand",x,z-w/2-4,0),"wait 1"); r=w/2+3; R.look(a+"_0",x,z,r); h=near("trapTrigger",x,z,r); print(a,h)
            if h: breakit(R,a,x,z,r,["call %s trapTrigger.SprungTrap"%h[0][0]])
        x,z,w=put(R,"sled","LogSled"); R.do(probe("Stand",x,z-9,0),"wait .6"); R.look("sled0",x,z,10); s_=near("activateSledPush",x,z,8)
        for k in range(3): R.do("call %s Transform.root.Translate 0,0,0.8"%s_[0][0]); R.look("sled%d"%(k+1),x,z,12,after=.3)
        R.finish(); replay(R,"rep"); replay(R,"back"); T.stop(); logs(); print(S.f)
