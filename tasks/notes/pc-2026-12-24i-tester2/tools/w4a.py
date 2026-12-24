import sys; sys.argv=["x"]
from fw import *
L=Tail(); R_("tab close","select e2e-burnA","restart e2e-burnA","wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"wait .5"); watch(); k=play("w4",55.3,63.5,[57.0,61.2]); esc(); time.sleep(1.2); print("left",on_(),q("Flames")[:120])
from PIL import Image
o=Image.new("RGB",(1280,720))
for i,p in enumerate(("fa_r1",k[0],"fa_l2",k[1])): o.paste(Image.open(OUT/(p+".png")).convert("RGB").resize((640,360)),((i//2)*640,(i%2)*360))
o.save(OUT/"cmp_an.jpg",quality=78)
for l in L():
    if re.search("could not be shown|xception",l) and "Bridge #" not in l: print(l[:200])
