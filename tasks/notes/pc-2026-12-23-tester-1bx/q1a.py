from cl import *
import subprocess
ED=lambda: G("BepInEx_Manager OverlayPlugin._host._hud.Widgets.Editing")
ns=[]
def ru(l,n,close=True):
    ns.append(n+"a"); ns.append(n+"b"); run(l,n); print("   ghost/edit",ED())
def cl0():
    R(["tab close"]); time.sleep(.2); x()
    for _ in range(3):
        if "rue" in ED(): key(ESC); time.sleep(.3)
def sh_(n,cols=4,w=480):
    from PIL import Image
    ims=[Image.open(os.path.join(SH,x+".jpg")) for x in ns]; ims=[m.resize((w,m.height*w//m.width)) for m in ims]; rows=[ims[k:k+cols] for k in range(0,len(ims),cols)]
    o=Image.new("RGB",(w*cols,sum(max(m.height for m in r) for r in rows))); y=0
    for r in rows:
        for k,m in enumerate(r): o.paste(m,(k*w,y))
        y+=max(m.height for m in r)
    o.save(os.path.join(SH,n+".jpg"),quality=80); ns.clear()
import sys
