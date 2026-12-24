import sys; sys.argv=["x","none"]
from hold import *
from PIL import Image
y2=j["at"]["y2"]; watch(); R_(*to(y2-5)); n=[]
while float(G.get(P,C+".T").split()[0])<y2-.1: time.sleep(.05)
R_("shot e2_a","wait 3","shot e2_b"); n=["e2_a","e2_b"]
R_("set %s %s._camView ThirdPerson"%(P,M),"wait 1.5","shot e2_c"); n.append("e2_c"); print(G.get(P,M+"._camView"),said(R_(Z+"Rain")[0]))
esc(); time.sleep(.8); print("on",on_()); shots(f,n)
o=Image.new("RGB",(1920,1080))
for i,p in enumerate([f/"run_y2.png",f/"e2_a.png",f/"e2_b.png",f/"e2_c.png"]): o.paste(Image.open(p).convert("RGB").resize((960,540),Image.LANCZOS),(i%2*960,i//2*540))
o.save("C:/ForestCopies/t56/hold_eye2.jpg",quality=85)
