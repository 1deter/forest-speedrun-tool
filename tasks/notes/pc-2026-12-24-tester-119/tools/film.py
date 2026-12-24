"""film.py <name> <secs>: small grey pictures of the game's window with real times; then every stretch of 0.4 s or more without any change, and a sheet"""
import rk,sys,time,pickle
from PIL import Image,ImageChops,ImageDraw
def film(secs,stop=None):
    F=[]; b=rk.box(); t0=time.time()
    while time.time()-t0<secs:
        im=rk.ImageGrab.grab(b,all_screens=True); F.append((time.time()-t0,im.convert("RGB").resize((320,180)))); 
        if stop and stop(F): break
        time.sleep(max(0,.05-(time.time()-t0-F[-1][0])))
    return F
def still(F,m=.4):
    out=[]; s=F[0][0]; p=F[0]
    for f in F[1:]:
        ch=ImageChops.difference(p[1],f[1]).convert("L").getextrema()[1]>0
        if ch:
            if f[0]-s>=m: out.append((round(s,2),round(f[0],2),round(f[0]-s,2)))
            s=f[0]
        p=f
    if F[-1][0]-s>=m: out.append((round(s,2),"end",round(F[-1][0]-s,2)))
    return out
def sheet(F,n,step=1.0,cols=6):
    P=[]; nx=0
    for t,im in F:
        if t>=nx: q=im.copy(); ImageDraw.Draw(q).text((4,4),"%.1f"%t,fill="yellow"); P.append(q); nx+=step
    o=Image.new("RGB",(320*cols,180*((len(P)+cols-1)//cols)))
    for i,q in enumerate(P): o.paste(q,(320*(i%cols),180*(i//cols)))
    o.resize((o.width*2//3,o.height*2//3)).save(rk.SH+"/%s.jpg"%n,quality=82)
