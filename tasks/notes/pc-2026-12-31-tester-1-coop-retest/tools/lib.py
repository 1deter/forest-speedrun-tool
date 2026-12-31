import sys,os,re,time,importlib.util
T=r"C:\ForestCopies\t2806r"; REF=T+r"\ref\scripts"
WT=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\practical-matsumoto-d1b6e7"
s=importlib.util.spec_from_file_location("rp",WT+r"\tasks\notes\T-2806-tools\run_pair.py"); R=importlib.util.module_from_spec(s); s.loader.exec_module(R)
C=R.load(REF); h,j=C.Side("host",r"C:\ForestCopies\2"),C.Side("join",r"C:\ForestCopies\3")
sys.stdout.reconfigure(encoding="utf-8",errors="replace")
RM=R.RUNMODE; LP="static:TheForest.Utils.LocalPlayer"
RX=r"Co-op run:|Run '|Run mode:|Run start|Run report|New game start|xception|couldn't be started|LobbyCreated|steam server|closed before the title|Pause menu"
def clean(l): return re.sub(r"The Forest Game \([^)]*\)","The Forest Game (<name>)",re.sub(r"\d{15,20}","<number>",l))
def say(side,mark,rx=RX,n=45):
    print("--- "+side.name)
    for l in [l for l in side.log_since(mark).splitlines() if re.search(rx,l) and "Bridge #" not in l and "RecastMesh" not in l][-n:]: print("   ",clean(l)[:340])
def logwait(side,mark,rx,sec):
    end=time.time()+sec
    while time.time()<end:
        m=re.search(rx,side.log_since(mark))
        if m: return clean(m.group(0))[:300]
        time.sleep(0.4)
    return None
def marks(name=None):
    a=(h.log_size(),j.log_size())
    if name: open(T+"\\mark-"+name,"w").write("%d %d"%a)
    return a
def mark(name): return tuple(int(x) for x in open(T+"\\mark-"+name).read().split())
def pic(tag,sides=(h,j)):
    from PIL import Image
    out=[]
    for x in sides:
        p=os.path.join(x.bridge,"r-%s.png"%tag)
        try: x.run("shot r-"+tag,timeout=20)
        except C.Stopped as e: print("no picture:",e); continue
        end=time.time()+10
        while time.time()<end:
            try: im=Image.open(p); im.load(); out.append(im.convert("RGB")); break
            except Exception: time.sleep(0.3)
    if out:
        o=Image.new("RGB",(800*len(out),450))
        for i,x in enumerate(out): o.paste(x.resize((800,450)),(800*i,0))
        o.save(T+"\\pics\\%s.jpg"%tag,quality=85); print("picture",tag)
def st(): 
    C.table([h,j],print)
    for x in (h,j): print(x.name,[x.get(LP,"Inventory.CurrentView"),"screen",x.get(C.SCREEN,"CoopSteamNGUI._currentScreen"),"title",bool(C.at_title(x))])
def skip():
    C.until("both in the plane",90,lambda:all(s.get("static:Clock","planecrash")=="True" for s in (h,j))); time.sleep(1)
    for s in (h,j): s.do("press Jump 3")
sys.path.insert(0,WT+r"\scripts")
import contextlib,io
def real(side,*args):
    """real keys / mouse into one copy's window (scripts/sendinput.py)"""
    import sendinput as SI
    SI.game_root=lambda *a: side.root
    b=io.StringIO()
    with contextlib.redirect_stdout(b): rc=SI.main([str(x) for x in args])
    print("real",side.name,args,b.getvalue().strip()); return rc
