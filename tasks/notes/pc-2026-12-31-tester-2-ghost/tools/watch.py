# the teammate's copy (practice file) looked at all the time: view, log lines and a picture about every second
from leave import *
from PIL import Image
def watch(tag,m,seconds,after,events=()):
    """Until `after` s past the teammate's control, at most `seconds`. events: (test(k), do) once each. Returns when each was seen."""
    t=time.time(); frames=[]; ctl=None; seen={}; done=set(); i=0; last=None
    while time.time()-t<seconds and (ctl is None or time.time()-ctl<after):
        k=time.time()-t
        try: v=j.get(LP,"Inventory.CurrentView")
        except C.Stopped: v=None
        if v!=last: print("%5.1f s: teammate's view %s"%(k,v)); last=v
        if v=="World" and ctl is None and any(x[3]=="PlaneCrash" or x[3]=="WakingUp" for x in frames): ctl=time.time(); print("%5.1f s: CONTROL"%k)
        for n,rx in (("no attempt","no attempt here[^\n]*"),("host left","the host left the game"),("lobby gone","the lobby's data is gone")):
            if n not in seen and re.search(rx,j.log_since(m)): seen[n]=time.time()-t; print("%5.1f s: log '%s'"%(seen[n],n), "" if ctl is None else "%.1f s after control seen"%(time.time()-ctl))
        for n,(test,do) in enumerate(events):
            if n not in done and test(k,v,ctl): done.add(n); print("%5.1f s: event %d"%(k,n)); do()
        p=os.path.join(j.bridge,"r-w%d.png"%i)
        if os.path.exists(p): os.remove(p)
        try: j.run("shot r-w%d"%i,timeout=6)
        except C.Stopped: i+=1; continue
        k=time.time()-t
        for _ in range(15):
            try: im=Image.open(p); im.load(); frames.append((k,im.convert("RGB"),None if ctl is None else time.time()-ctl,v)); break
            except Exception: time.sleep(0.1)
        i+=1
    n=len(frames); o=Image.new("RGB",(1920,270*((n+3)//4)))
    for q,(k,im,c,v) in enumerate(frames): o.paste(im.resize((480,270)),(480*(q%4),270*(q//4)))
    o.save(T+"\\pics\\%s.jpg"%tag,quality=88)
    print("pictures:",["%.1f%s"%(k,"" if c is None else " (+%.1f)"%c) for k,_,c,_ in frames])
    for q,(k,im,c,v) in enumerate(f for f in frames if f[2] is not None): im.save(T+"\\pics\\%s-ctl%d.png"%(tag,q))
    return seen,ctl
def rejoin():
    n=R.create(C,h,"HOST GAME is there"); leave(); b=j.log_size()
    j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); C.until("invited",60,lambda:C.INVITED in j.log_since(b))
    j.do("wait 1","call %s AutoJoinAfterMPInvite.OnClientNewGame"%C.TITLE); C.until("lobby",60,lambda:j.get("static:CoopLobby","IsInLobby")=="True"); time.sleep(3); print("teammate in the lobby")
def planes(): return all(s.get("static:Clock","planecrash")=="True" for s in (h,j))
