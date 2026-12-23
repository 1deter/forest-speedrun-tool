from s18 import *
if __name__=="__main__":
    W_={"cab%d"%i:"LogCabin" for i in range(6)}
    with Session("s19",["LogCabin"]) as S:
        T=S.T; T.spread(); layout(T,W_); T.spot(); R=Rec(S,None); R.begin(); G.run("set %s SpikeMs 8"%F)
        try:
            for i,a in enumerate([a for a in W_ if a in T.plots]):
                on=i%4 in(0,3); R.do("set %s %s._timer._recordBuildings %s"%(P,S.M,"true" if on else "false")); x,z,w=put(R,a,"LogCabin"); R.do(probe("Stand",x,z-w/2-4,0),"wait 2")
                c=collapse(R,x,z,w/2+2) or collapse(R,x,z,w/2+3,"BuildingHealthChunk")
                r=R.do("call %s Spikes"%F,"wait 1","call %s Spikes"%F,*c,"wait 1.2","call %s Spikes"%F); v=[re.sub(r" \(frame [^)]*\)","",said(b))[:130] for b in r if b.cmd.endswith("Spikes")]
                print("  recorder %-3s idle: %s | cabin breaks: %s"%("on" if on else "off",v[1],v[2]),flush=True)
            print("  ",said(R.do(SPENT)[0]))
        finally: G.run("set %s %s._timer._recordBuildings true"%(P,S.M),"set %s SpikeMs 25"%F,errors_ok=True)
