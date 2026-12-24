from h4 import *
from PIL import Image
import numpy as np
dllC(); L=Tail(); sp,hx,hz,at=json.loads(open(BD+"/house_off.json").read()); ST5=lambda: said(R_("call static:Fp5 Blood")[0])[:60]+" food "+str(G.get("static:TheForest.Utils.LocalPlayer","Stats.Fullness"))+" armour "+str(G.get("static:TheForest.Utils.LocalPlayer","Stats.Armor"))
R_("tab close","select "+sp,"set static:PlayerPreferences ShowOverlayIcons false","tp 640 95.1 -660 0","wait .5"); print("before",ST5()); watch(); n=[]
for d,T in at[:3]: R_(*to(T+.004,"true"),"wait .5","shot hx_%d"%d,house("hx_%d"%d,hx,hz)); n.append("hx_%d"%d)
R_("call %s %s.ToggleReplayCamera"%(P,M),"set static:PlayerPreferences ShowOverlayIcons true"); print("after",ST5()); shots(Path(BD),n); logs_(L); print(on_())
def yb(p):
    a=np.asarray(Image.open(p).convert("RGB").crop((700,440,1160,640)),int); m=(a[...,0]>220)&(a[...,1]>150)&(a[...,2]<70); ys,xs=np.where(m)
    if not len(xs): return None
    cx,cy=int(np.median(xs)),int(np.median(ys)); k=(abs(xs-cx)<30)&(abs(ys-cy)<30); return "yellow w %d h %d at %d,%d"%(np.ptp(xs[k])+1,np.ptp(ys[k])+1,700+cx,440+cy)
for d in (5,9,20): print(d,"run",yb(BD+"/hoff_%d.png"%d),"| replay, icons on",yb(BD+"/hoffr_%d.png"%d),"| replay, icons off",yb(BD+"/hx_%d.png"%d))
