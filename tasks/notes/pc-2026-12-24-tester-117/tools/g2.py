from g1g import *
from PIL import ImageChops,ImageStat
Z=lambda c:R([c]).split("returned")[-1].split("\n")[0].strip()[:700]
def dif(a,b,box=None):
    A,B=[Image.open(SH+"/%s.jpg"%x) for x in(a,b)]; d=ImageChops.difference(A,B).convert("L"); d=d.crop(box) if box else d
    return "mean %.2f, over 40: %d px"%(ImageStat.Stat(d).mean[0],sum(1 for v in d.getdata() if v>40))
def three(tag,kind,d,up=0,side=0,ground=False,crop=None):
    """paused replay: no animal, animal there while hidden, animal there with the hiding stopped, then hiding on again"""
    print(kind,Z("call static:An8 Pin %s %s %s %s %s 0"%(kind,d,up,side,str(ground).lower()))); R(["wait .7"]); S(tag+"H",crop,w=900); print("  end of frame:",Z("call static:An8 EndOf")[:260])
    Z("call static:An8 Away"); R(["wait .5"]); S(tag+"0",crop,w=900); print("  hidden vs empty:",dif(tag+"H",tag+"0"))
    R(["set BepInEx_Manager OverlayPlugin._host._modules[practicerun].enabled true"]) if 0 else None
def shown(tag,kind,d,up=0,side=0,ground=False,crop=None):
    print(kind,Z("call static:An8 Pin %s %s %s %s %s 0"%(kind,d,up,side,str(ground).lower()))); R(["wait .7"]); S(tag+"S",crop,w=900); Z("call static:An8 Away")
def join(names,out,w=640):
    A=[Image.open(SH+"/%s.jpg"%n) for n in names]; h=w*A[0].height//A[0].width; o=Image.new("RGB",(w*2,h*((len(A)+1)//2))); [o.paste(a.resize((w,h)),((i%2)*w,(i//2)*h)) for i,a in enumerate(A)]; o.save(SH+"/%s.jpg"%out,quality=85)
def open_(spot,body,cam):
    if on(): esc()
    R(["tab close","select "+spot,"go "+spot,"wait 1","tp "+body,"wait 1.5","call %s.ToggleReplayCamera"%PM])
    for _ in range(20):
        if on(): break
        time.sleep(.2)
    if not on(): raise SystemExit("no WATCH")
    R(["set %s.Paused true"%CK]); free(*cam)
