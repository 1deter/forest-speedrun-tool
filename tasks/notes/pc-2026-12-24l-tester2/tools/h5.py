from h4 import *
dllC(); L=Tail(); sp,hx,hz,at=json.loads(open(BD+"/house_off.json").read())
R_("tab close","select "+sp,"set static:PlayerPreferences ShowOverlayIcons true","tp 640 95.1 -660 0","wait .5"); watch(); n=[]
for d,T in at: R_(*to(T+.004,"true"),"wait .5","shot hoffr_%d"%d,house("hoffr_%d"%d,hx,hz)); n.append("hoffr_%d"%d)
R_("call %s %s.ToggleReplayCamera"%(P,M),"wait .8"); shots(Path(BD),n); logs_(L); print(on_())
from PIL import Image
o=Image.new("RGB",(1200,840))
for i,d in enumerate((5,9,20)):
    for j,k in enumerate(("hoff","hoffr")): o.paste(Image.open(BD+"/%s_%d.png"%(k,d)).convert("RGB").crop((560,240,1360,1080)).resize((400,420)),(i*400,j*420))
o.save(BD+"/hcmp.jpg",quality=85)
