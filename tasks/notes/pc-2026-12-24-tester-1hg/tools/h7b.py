from h7 import *
def z(n): return [re.search(r"lpos \S+?,\S+?,(\S+)",l).group(1) for h in("Home","Flag") for l in open(D_+"%s_%s.txt"%(n,h)) if l[:4]=="COPY"], [re.search(r"vp (\S+)",l).group(1) for h in("Home","Flag") for l in open(D_+"%s_%s.txt"%(n,h)) if l[:2]=="H " and "active True" in l]
for w,h in((2560,1440),(1280,720)): on(w,h); rep(str(h))
R(["call %s.ToggleReplayCamera"%M,"wait 1"]); print("cam",G(M+"._camOn"))
for w,h in((1280,720),(2560,1440)): on(w,h); own(str(h))
on(1920,1080); own("1080")
for h in("1080","1440","720"):
    for n in("house","flag"): print(h,n,"replay",z("p%s_%s"%(h,n))[0],"own",z("o%s_%s"%(h,n))[1])
from PIL import Image
o=Image.new("RGB",(1200,1260)); D=q.DIR
C={"house":(.49,.56),"flag":(.501,.245)}
for r,(n,h) in enumerate([(n,h) for n in("house","flag") for h in(1080,1440,720)]):
    for c,k in enumerate(("r_","o%d_"%h,"p%d_"%h)):
        f=os.path.join(D,k+n+".png")
        if k=="r_" and h!=1080: continue
        im=Image.open(f).convert("RGB"); W_,H_=im.size; x,y=C[n]; s=105*H_//1080
        im=im.crop((int(x*W_)-2*s,int(y*H_)-s,int(x*W_)+2*s,int(y*H_)+s)); o.paste(im.resize((400,200)),(c*400,r*210))
o.save("../shots/h7cmp.jpg",quality=90)
