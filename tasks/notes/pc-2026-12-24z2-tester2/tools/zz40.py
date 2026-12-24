"""T-1588 40: taken off for good while the runner crosses the 100 m border; run against replay at the same moments, forward and back"""
import sys; sys.argv[1:]=["b"]
from b23 import *
SEL=os.environ.get("SEL","holder,cabin").split(","); W={"holder":"LogHolder","cabin":"LogCabin"}; W={k:W[k] for k in SEL}
with Session("y40",sorted(W.values())) as S:
    T=S.T; T.spread(); layout(T,W); T.spot(); R=Rec(S,None); pl={a:put(R,a,k) for a,k in W.items()}
    L_=lambda a,lb,af: R.look(a+"_"+lb,pl[a][0],pl[a][1],pl[a][2]/2+3,True,af)
    if "holder" in pl:
        x,z,w=pl["holder"]; R.do(probe("Stand",x,z-w/2-3,0),"wait .6"); ih=near("ItemHolder",x,z,3)[0][0]; R.do("set %s ItemHolder.Items 5"%ih,"call %s ItemHolder.OnDeserialized"%ih,"wait .5"); print("logs in the holder",R.do("get %s ItemHolder.Items"%ih)[0].lines)
    R.begin()
    for a,(x,z,w) in pl.items():
        near_=probe("Stand",x,z-w/2-3,0); far=probe("Stand",x,z-125,0)
        if a=="holder": off=lambda i:"call %s ItemHolder.forceRemoveItem"%ih
        else:
            ch=near("BuildingHealthChunk",x,z,w/2+3); print("chunks",len(ch)); 
            print("piece renderers before",[q.lines[0][-40:] if q.lines else q.error for q in R.do(*["get %s Renderer.enabled"%c[0] for c in ch],quiet=True)])
            off=lambda i:"call %s BuildingHealthChunk.Collapse %.2f,%.2f,%.2f"%((ch[i][0],)+tuple(ch[i][1]))
        R.do(near_,"wait 1"); L_(a,"0near",0)
        R.do(off(0),"wait .05",far); print("  gone, then away:",G.pos()); L_(a,"1far",.1); L_(a,"1far2",1.2)
        R.do(near_); L_(a,"1back",.3); L_(a,"1back2",1.2)
        R.do(far,"wait .02",off(1)); L_(a,"2far",.1); L_(a,"2far2",1.2); R.do(near_); L_(a,"2back",.3); L_(a,"2back2",1.5)
        if a=="holder": print("logs left",R.do("get %s ItemHolder.Items"%ih)[0].lines)
    R.finish(); R.replay(); R.replay("back",-1); T.stop(); logs(); print(S.f)
