import sys; sys.argv=["ico.py","none"]
from ico import *
f,sp,at=json.loads(J.read_text()); f=Path(f); d=dict(at); L=Tail(); TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
R_("tab close","select "+sp,tg,"wait 3","set %s %s._camView FirstPerson"%(P,M)); n=[]
def to(T,k,w=.3): n.append(k); return ["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.4f"%(P,C,T),"wait %s"%w,"shot "+k,"wait .05"]
a,b=d["in0"],d["in1"]; print("in0 to in1",a,b); K=18
l=[]
for k in range(K+1): l+=to(a+(b-a)*k/K,"sl_%d"%k)
R_(*l,timeout=80); l=[]
for k in("out3","out16","out17"): l+=to(d[k]+.004,"rep2_"+k,1.5)
R_(*l,timeout=60); n.append("own_menu"); n.append("closed"); R_(*to(d["d20"],"bar",.2),TG,"wait .9","shot own_menu","press Esc","wait .9","shot closed","wait .1")
v=R_("get static:TheForest.Utils.LocalPlayer Stats.Health","get static:PlayerPreferences ShowOverlayIcons","get static:PlayerPreferences OverlayIconsGrouping"); print([b_.lines for b_ in v]); shots(f,n); R_(tg,"wait 2","shot after","wait .2"); shots(f,["after"])
def sh(names,box,w,cols,out):
    h=int(w*(box[3]-box[1])/(box[2]-box[0])); o=Image.new("RGB",(cols*w,-(-len(names)//cols)*(h+2)))
    for i,k in enumerate(names): im=Image.open(f/(k+".png")).convert("RGB").crop(box).resize((w,h),Image.LANCZOS); ImageDraw.Draw(im).text((4,3),k,fill="red"); o.paste(im,(i%cols*w,i//cols*(h+2)))
    o.save("C:/ForestCopies/t55/"+out,quality=88)
sh(["sl_%d"%k for k in range(K+1)],(0,500,1300,700),640,3,"sl.jpg"); sh(["run_out3","rep2_out3","run_out16","rep2_out16","run_out17","rep2_out17","bar","own_menu","closed","after"],(0,0,1920,1080),480,4,"ico5.jpg")
print([q.split("]",1)[-1][:200] for q in L() if re.search("Exception|\\[Error",q) and "Bridge #" not in q])
