# c.py : helpers for the crate steps; exec'd
import sys,time,subprocess,re;sys.path.insert(0,'scripts');import e2e
from PIL import Image
g=e2e.Game(); ME="static:TheForest.Utils.LocalPlayer"; P=re.compile(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)")
def run(*l): return g.run(*l,errors_ok=True,timeout=300)
def near(kind,m,skip="Stick_High"):
    o=[]
    for l in run("type %s %g max=200"%(kind,m))[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.*?)\s+\(",l); p=P.search(l)
        if h and p and not(skip and skip in l): o.append((h.group(1),h.group(2).split("/")[-2]+"/"+h.group(2).split("/")[-1] if "/" in h.group(2) else h.group(2),tuple(float(v) for v in p.groups())))
    return o
def tilt(p): return ("set %s CamRotator.targetAngles %d,0,0"%(ME,-p),"set %s CamRotator.followAngles %d,0,0"%(ME,-p),"set %s CamRotator.fixCameraRotation true"%ME)
def shot(n):
    run("shot t96-"+n); time.sleep(.7); Image.open(e2e.BRIDGE/("t96-%s.png"%n)).convert("RGB").resize((960,540)).save("C:/ForestCopies/t96/out/%s.jpg"%n)
def click(hold=.12): print(subprocess.run([sys.executable,"scripts/sendinput.py","click","0.2","960","540","left",str(hold)],capture_output=True,text=True).stdout.strip()[-150:])
def sheet(*n):
    ims=[Image.open("C:/ForestCopies/t96/out/%s.jpg"%i) for i in n]; s=Image.new("RGB",(1920,540*((len(ims)+1)//2)))
    for i,m in enumerate(ims): s.paste(m,(i%2*960,i//2*540))
    s.save("C:/ForestCopies/t96/out/sheet-%s.jpg"%n[0],quality=80)
def ready(at,back=1.6,pitch=35):
    run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tp %.2f %.2f %.2f 270"%(at[0]+back,at[1]+.6,at[2]),*tilt(pitch))
LOG=e2e.GAME_ROOT/"BepInEx/LogOutput.log"
LOG=__import__("pathlib").Path(LOG)
def mark(): return LOG.stat().st_size
def said(m,*w):
    t=LOG.read_bytes()[m:].decode("utf-8","replace"); return [l[:260] for l in t.splitlines() if any(x in l for x in w)]
def d(a,b): return sum((x-y)**2 for x,y in zip(a,b))**.5
def crates(at,m=2.0): return [(n.split("/")[-1],h,tuple(round(v,2) for v in p)) for h,n,p in near("BreakCrate",8) if d(p,at)<m]
def picks(at,m=3.0): return sorted((n,h,tuple(round(v,1) for v in p)) for h,n,p in near("PickUp",8) if d(p,at)<m)
def left(): return [l.strip()[:120] for l in run("roots Crate max=40")[0].lines if "#" in l]
def look(tag,at): print("%-12s crates %s | pickups %s | roots %s"%(tag,crates(at),picks(at),left()),flush=True); shot(tag)
def axe(at,most=6):
    n0=len(crates(at))
    for i in range(1,most+1):
        click(); time.sleep(1.3)
        if len(crates(at))<n0: return i
    return None
