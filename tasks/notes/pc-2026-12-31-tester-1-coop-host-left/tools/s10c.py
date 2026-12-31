# step 10 again: a picture of the teammate about every second from START GAME to control
from leave import *
from PIL import Image
real(h,"key",0.3,"41",0.08); n=R.create(C,h,"HOST GAME"); leave()
b=j.log_size(); j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); C.until("invited",40,lambda:C.INVITED in j.log_since(b))
j.do("wait 1","call %s AutoJoinAfterMPInvite.OnClientNewGame"%C.TITLE); C.until("lobby",40,lambda:j.get("static:CoopLobby","IsInLobby")=="True"); time.sleep(3)
a=marks("s10c"); C.begin(h,print); t=time.time(); frames=[]; said=None; skipped=False; i=0; ctl=None
while time.time()-t<58 and (ctl is None or time.time()-ctl<4):
    if said is None and "no attempt here" in j.log_since(a[1]): said=time.time()-t; print("the line came %.1f s after START GAME"%said)
    p=os.path.join(j.bridge,"r-n%d.png"%i)
    if os.path.exists(p): os.remove(p)
    try: j.run("shot r-n%d"%i,timeout=6)
    except C.Stopped: continue
    k=time.time()-t
    for _ in range(12):
        try: im=Image.open(p); im.load(); frames.append((k,im.convert("RGB").resize((480,270)))); break
        except Exception: time.sleep(0.15)
    i+=1
    try: v=j.get(LP,"Inventory.CurrentView")
    except C.Stopped: continue
    if v=="PlaneCrash" and not skipped and said and k>said+16: skipped=True; print("skip at %.1f s"%k); [s.run("press Jump 3") for s in (h,j)]
    if v=="World" and ctl is None: ctl=time.time(); print("control seen at %.1f s"%k)
print("pictures at",["%.1f"%k for k,_ in frames])
n=len(frames); o=Image.new("RGB",(1920,270*((n+3)//4)))
for q,(k,im) in enumerate(frames): o.paste(im,(480*(q%4),270*(q//4)))
o.save(T+r"\pics\s10c.jpg",quality=88)
